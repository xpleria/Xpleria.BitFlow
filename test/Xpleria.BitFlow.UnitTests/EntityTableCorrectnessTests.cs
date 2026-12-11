// -------------------------------------------------------------------------------
// <copyright file="EntityTableCorrectnessTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using Xpleria.BitFlow.EFCore;
using Xpleria.BitFlow.EFCore.Config;
using Xpleria.BitFlow.EFCore.Providers;
using Xpleria.BitFlow.Receivers;
using Xpleria.BitFlow.StateProviders;
using Xunit;

/// <summary>
/// Regression tests for the correctness defects found by the 2026-12-04 assessment
/// (agent-docs/02-forge/03-quality-roadmap, findings C1–C4), run against real SQLite.
/// </summary>
public sealed class EntityTableCorrectnessTests : IAsyncLifetime
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private SqliteTestDbContext context;

    public async Task InitializeAsync()
    {
        await this.connection.OpenAsync();
        var options = new DbContextOptionsBuilder<SqliteTestDbContext>().UseSqlite(this.connection).Options;
        this.context = new SqliteTestDbContext(options);
        await this.context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await this.context.DisposeAsync();
        await this.connection.DisposeAsync();
    }

    // C1: Count must bound the number of *matching* entities, not the rows read before filtering.
    [Fact]
    public async Task GetAllAsync_WithCountAndPredicate_ReturnsCountMatchingEntities()
    {
        var table = this.CreateTable();
        var start = DateTime.UtcNow;
        for (var i = 0; i < 10; i++)
        {
            await table.AddAsync(new SqliteTestEntity { Id = Guid.NewGuid(), Name = i % 2 == 0 ? "even" : "odd", LastUpdated = start.AddSeconds(i) });
        }

        await table.SaveChangesAsync();

        var result = await ToListAsync(table.GetAllAsync(new QueryOptions<SqliteTestEntity>(Count: 3, Predicate: e => e.Name == "even")));

        result.Count.ShouldBe(3);
        result.ShouldAllBe(e => e.Name == "even");
    }

    // C2: an update with a detached instance (the normal case for a provider that maps a DTO)
    // must store the incoming values, not silently keep the old ones.
    [Fact]
    public async Task UpdateAsync_WithDetachedEntity_PersistsIncomingValues()
    {
        var table = this.CreateTable();
        var id = Guid.NewGuid();
        await table.AddAsync(new SqliteTestEntity { Id = id, Name = "before" });
        await table.SaveChangesAsync();
        this.context.ChangeTracker.Clear();

        await table.UpdateAsync(new SqliteTestEntity { Id = id, Name = "after" });
        await table.SaveChangesAsync();
        this.context.ChangeTracker.Clear();

        (await table.GetOneAsync(id))!.Name.ShouldBe("after");
    }

    // C2, provider level: the receivers are told about values that are actually stored.
    [Fact]
    public async Task DbProvider_UpdateAsync_StoresTheValuesItNotifies()
    {
        var (provider, receiver) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));
        var id = await provider.AddAsync(new NamedModel(Guid.NewGuid(), "before"));
        this.context.ChangeTracker.Clear();

        (await provider.UpdateAsync(new NamedModel(id, "after"))).ShouldBeTrue();
        this.context.ChangeTracker.Clear();

        await provider.FlushNotificationsAsync();
        receiver.Updated.ShouldHaveSingleItem().Name.ShouldBe("after");
        (await provider.GetOneAsync(id))!.Name.ShouldBe("after");
    }

    // C3: a database failure must surface to the caller instead of being reported as "0 rows".
    [Fact]
    public async Task SaveChangesAsync_WhenTheDatabaseRejectsTheWrite_Throws()
    {
        var table = this.CreateTable();
        var id = Guid.NewGuid();
        await table.AddAsync(new SqliteTestEntity { Id = id, Name = "first" });
        await table.SaveChangesAsync();
        this.context.ChangeTracker.Clear();

        await table.AddAsync(new SqliteTestEntity { Id = id, Name = "duplicate key" });

        await Should.ThrowAsync<DbUpdateException>(() => table.SaveChangesAsync());
    }

    // C3, provider level: the original database exception reaches the caller.
    [Fact]
    public async Task DbProvider_AddAsync_WhenTheDatabaseRejectsTheWrite_ThrowsTheDatabaseException()
    {
        var (provider, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));
        var id = await provider.AddAsync(new NamedModel(Guid.NewGuid(), "first"));
        this.context.ChangeTracker.Clear();

        await Should.ThrowAsync<DbUpdateException>(() => provider.AddAsync(new NamedModel(id, "duplicate key")));
    }

    // C4: a table configured for soft delete keeps the row and marks it deleted.
    [Fact]
    public async Task DbProvider_DeleteAsync_WithSoftDeleteTable_MarksTheRowDeleted()
    {
        var (provider, receiver) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true, softDelete: true));
        var id = await provider.AddAsync(new NamedModel(Guid.NewGuid(), "doomed"));
        this.context.ChangeTracker.Clear();

        (await provider.DeleteAsync(id)).ShouldBeTrue();
        this.context.ChangeTracker.Clear();

        var row = await this.context.Entities.IgnoreQueryFilters().SingleAsync(e => e.Id == id);
        row.IsDeleted.ShouldBeTrue();
        await provider.FlushNotificationsAsync();
        receiver.Deleted.ShouldHaveSingleItem().Id.ShouldBe(id);
    }

    // C4: the default stays a hard delete, so existing callers keep their behaviour.
    [Fact]
    public async Task DbProvider_DeleteAsync_ByDefault_RemovesTheRow()
    {
        var (provider, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));
        var id = await provider.AddAsync(new NamedModel(Guid.NewGuid(), "doomed"));
        this.context.ChangeTracker.Clear();

        (await provider.DeleteAsync(id)).ShouldBeTrue();
        this.context.ChangeTracker.Clear();

        (await this.context.Entities.IgnoreQueryFilters().AnyAsync(e => e.Id == id)).ShouldBeFalse();
    }

    private static async Task<List<T>> ToListAsync<T>(IAsyncEnumerable<T> source)
    {
        var list = new List<T>();
        await foreach (var item in source)
        {
            list.Add(item);
        }

        return list;
    }

    private SqliteTestEntityTable CreateTable()
    {
        var services = new ServiceCollection();
        services.AddSingleton(this.context);
        return new SqliteTestEntityTable(services.BuildServiceProvider(), NullLogger.Instance, new TableConfig(deleteAllowed: true, updateAllowed: true));
    }

    private (NamedModelDbProvider Provider, RecordingReceiver Receiver) CreateProvider(ITableConfig config)
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton(this.context);
        services.AddSingleton(sp => new SqliteTestEntityTable(sp, NullLogger.Instance, config));
        services.AddSingleton<NamedModelStateProvider>();
        services.AddSingleton<RecordingReceiver>();
        var serviceProvider = services.BuildServiceProvider();
        return (
            new NamedModelDbProvider(serviceProvider, serviceProvider.GetRequiredService<ILogger<DbProvider<Guid, NamedModel, SqliteTestEntity, SqliteTestEntityTable, RecordingReceiver, NamedModelStateProvider>>>()),
            serviceProvider.GetRequiredService<RecordingReceiver>());
    }
}

/// <summary>The public model mapped to <see cref="SqliteTestEntity"/>.</summary>
internal sealed class NamedModel : DataModel<Guid>
{
    public NamedModel(Guid id, string name)
        : base(id) => this.Name = name;

    public string Name { get; set; }
}

internal sealed class NamedModelStateProvider : StateProvider<NamedModel>
{
    public NamedModelStateProvider(ILogger<ReadOnlyStateProvider<NamedModel>> logger)
        : base(logger)
    {
    }
}

internal sealed class RecordingReceiver : EmptyDataReceiver<NamedModel>
{
    public List<NamedModel> Updated { get; } = [];

    public List<NamedModel> Deleted { get; } = [];

    public override Task UpdatedAsync(NamedModel dataObject, CancellationToken cancellationToken = default)
    {
        this.Updated.Add(dataObject);
        return Task.CompletedTask;
    }

    public override Task DeletedAsync(NamedModel dataObject, CancellationToken cancellationToken = default)
    {
        this.Deleted.Add(dataObject);
        return Task.CompletedTask;
    }
}

internal sealed class NamedModelDbProvider : DbProvider<Guid, NamedModel, SqliteTestEntity, SqliteTestEntityTable, RecordingReceiver, NamedModelStateProvider>
{
    public NamedModelDbProvider(IServiceProvider serviceProvider, ILogger<DbProvider<Guid, NamedModel, SqliteTestEntity, SqliteTestEntityTable, RecordingReceiver, NamedModelStateProvider>> logger)
        : base(serviceProvider, logger)
    {
    }

    public override NamedModel Map(SqliteTestEntity entity) => new(entity.Id, entity.Name) { LastUpdated = entity.LastUpdated };

    public override SqliteTestEntity Map(NamedModel dataObject) => new() { Id = dataObject.Id, Name = dataObject.Name, LastUpdated = dataObject.LastUpdated };
}
