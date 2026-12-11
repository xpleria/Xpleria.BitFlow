// -------------------------------------------------------------------------------
// <copyright file="DbProviderBehaviourTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using System;
using System.Collections.Generic;
using System.Linq;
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
using Xpleria.BitFlow.Providers;
using Xunit;

/// <summary>
/// Behaviour of <see cref="DbProvider{TKey, TDataType, TEntity, TTable, TReceiver, TStateProvider}"/> against real SQLite:
/// the add, query, update and delete paths, and how the table config and hooks decide their results.
/// </summary>
public sealed class DbProviderBehaviourTests : IAsyncLifetime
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

    [Fact]
    public async Task AddRangeAsync_SavesEveryModelAndReturnsTheCount()
    {
        var (provider, _, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));

        var saved = await provider.AddRangeAsync(new[] { new NamedModel(Guid.NewGuid(), "a"), new NamedModel(Guid.NewGuid(), "b") });

        saved.ShouldBe(2);
        this.context.ChangeTracker.Clear();
        this.context.Entities.Count().ShouldBe(2);
    }

    [Fact]
    public async Task AddRangeAsync_EmptyInput_ReturnsZero()
    {
        var (provider, _, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));

        (await provider.AddRangeAsync(new List<NamedModel>())).ShouldBe(0);
    }

    [Fact]
    public async Task AddRangeAsync_HookFiltersEverything_ReturnsZero()
    {
        var (provider, _, table) = this.CreateHookedProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));
        table.AllowAdd = _ => false;

        (await provider.AddRangeAsync(new[] { new NamedModel(Guid.NewGuid(), "x") })).ShouldBe(0);
    }

    [Fact]
    public async Task AddAsync_HookRejectsModel_ThrowsApplicationException()
    {
        var (provider, _, table) = this.CreateHookedProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));
        table.AllowAdd = _ => false;

        var exception = await Should.ThrowAsync<ApplicationException>(() => provider.AddAsync(new NamedModel(Guid.NewGuid(), "rejected")));

        exception.Message.ShouldBe("Unable to add data model to database");
    }

    [Fact]
    public async Task GetAllAsync_ReturnsEveryModelMappedFromItsEntity()
    {
        var (provider, _, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));
        await provider.AddAsync(new NamedModel(Guid.NewGuid(), "first"));
        await provider.AddAsync(new NamedModel(Guid.NewGuid(), "second"));
        this.context.ChangeTracker.Clear();

        var names = (await ToListAsync(provider.GetAllAsync())).Select(m => m.Name).OrderBy(n => n).ToList();

        names.ShouldBe(new[] { "first", "second" });
    }

    [Fact]
    public async Task ExecuteQueryAsync_ModelPredicate_ReturnsMatchingModels()
    {
        var (provider, _, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));
        await provider.AddAsync(new NamedModel(Guid.NewGuid(), "keep"));
        await provider.AddAsync(new NamedModel(Guid.NewGuid(), "drop"));
        this.context.ChangeTracker.Clear();

        var matches = await ToListAsync(provider.ExecuteQueryAsync(new DataQueryOptions<NamedModel>(Predicate: m => m.Name == "keep")));

        matches.ShouldHaveSingleItem().Name.ShouldBe("keep");
    }

    [Fact]
    public async Task ExecuteQueryAsync_EntityPredicate_ReturnsMatchingMappedModels()
    {
        var (provider, _, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));
        await provider.AddAsync(new NamedModel(Guid.NewGuid(), "keep"));
        await provider.AddAsync(new NamedModel(Guid.NewGuid(), "drop"));
        this.context.ChangeTracker.Clear();

        var matches = await ToListAsync(provider.ExecuteQueryAsync(new QueryOptions<SqliteTestEntity>(Predicate: e => e.Name == "keep")));

        matches.ShouldHaveSingleItem().Name.ShouldBe("keep");
    }

    [Fact]
    public async Task ExecuteQueryAsync_NoModelOptions_ReturnsEveryModel()
    {
        var (provider, _, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));
        await provider.AddAsync(new NamedModel(Guid.NewGuid(), "a"));
        await provider.AddAsync(new NamedModel(Guid.NewGuid(), "b"));
        this.context.ChangeTracker.Clear();

        var results = await ToListAsync(provider.ExecuteQueryAsync());

        results.Count.ShouldBe(2);
    }

    [Fact]
    public async Task ExecuteQueryAsync_ModelPredicateAndQuery_AppliesPredicateThenQuery()
    {
        var (provider, _, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));
        await provider.AddAsync(new NamedModel(Guid.NewGuid(), "b"));
        await provider.AddAsync(new NamedModel(Guid.NewGuid(), "a"));
        await provider.AddAsync(new NamedModel(Guid.NewGuid(), "x"));
        this.context.ChangeTracker.Clear();

        var results = await ToListAsync(provider.ExecuteQueryAsync(new DataQueryOptions<NamedModel>(
            Predicate: m => m.Name != "x",
            Query: items => items.OrderBy(m => m.Name))));

        results.Select(m => m.Name).ShouldBe(new[] { "a", "b" });
    }

    [Fact]
    public async Task ExecuteQueryAsync_EntityQuery_RunsTheQueryInTheDatabase()
    {
        var (provider, _, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));
        await provider.AddAsync(new NamedModel(Guid.NewGuid(), "keep"));
        await provider.AddAsync(new NamedModel(Guid.NewGuid(), "drop"));
        this.context.ChangeTracker.Clear();

        var results = await ToListAsync(provider.ExecuteQueryAsync(new QueryOptions<SqliteTestEntity>(Query: q => q.Where(e => e.Name == "keep"))));

        results.ShouldHaveSingleItem().Name.ShouldBe("keep");
    }

    [Fact]
    public async Task ExecuteQueryAsync_ModelQuery_FiltersTheMappedModels()
    {
        var (provider, _, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));
        await provider.AddAsync(new NamedModel(Guid.NewGuid(), "keep"));
        await provider.AddAsync(new NamedModel(Guid.NewGuid(), "drop"));
        this.context.ChangeTracker.Clear();

        var results = await ToListAsync(provider.ExecuteQueryAsync(new DataQueryOptions<NamedModel>(Query: items => items.Where(m => m.Name == "keep"))));

        results.ShouldHaveSingleItem().Name.ShouldBe("keep");
    }

    [Fact]
    public async Task ExecuteQueryAsync_NullEntityOptions_Throws()
    {
        var (provider, _, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));

        await Should.ThrowAsync<ArgumentNullException>(() => ToListAsync(provider.ExecuteQueryAsync((QueryOptions<SqliteTestEntity>)null)));
    }

    [Fact]
    public async Task GetOneAsync_ExistingId_ReturnsTheMappedModel()
    {
        var (provider, _, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));
        var id = await provider.AddAsync(new NamedModel(Guid.NewGuid(), "found"));
        this.context.ChangeTracker.Clear();

        (await provider.GetOneAsync(id)).Name.ShouldBe("found");
    }

    [Fact]
    public async Task GetOneAsync_UnknownId_ReturnsNull()
    {
        var (provider, _, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));

        (await provider.GetOneAsync(Guid.NewGuid())).ShouldBeNull();
    }

    [Fact]
    public async Task DeleteAsync_UnknownId_ReturnsFalse()
    {
        var (provider, receiver, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));

        (await provider.DeleteAsync(Guid.NewGuid())).ShouldBeFalse();
        await provider.FlushNotificationsAsync();
        receiver.Deleted.ShouldBeEmpty();
    }

    [Fact]
    public async Task DeleteAsync_TableDoesNotAllowDelete_ReturnsFalseAndKeepsRow()
    {
        var (provider, receiver, _) = this.CreateProvider(new TableConfig(deleteAllowed: false, updateAllowed: true));
        var id = Guid.NewGuid();
        this.context.Entities.Add(new SqliteTestEntity { Id = id, Name = "protected" });
        await this.context.SaveChangesAsync();
        this.context.ChangeTracker.Clear();

        (await provider.DeleteAsync(id)).ShouldBeFalse();

        await provider.FlushNotificationsAsync();
        receiver.Deleted.ShouldBeEmpty();
        (await provider.GetOneAsync(id)).ShouldNotBeNull();
    }

    [Fact]
    public async Task DeleteAsync_HookRejects_ReturnsFalseAndKeepsRow()
    {
        var (provider, receiver, table) = this.CreateHookedProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));
        var id = await provider.AddAsync(new NamedModel(Guid.NewGuid(), "kept"));
        this.context.ChangeTracker.Clear();
        table.AllowDelete = _ => false;

        (await provider.DeleteAsync(id)).ShouldBeFalse();

        await provider.FlushNotificationsAsync();
        receiver.Deleted.ShouldBeEmpty();
        (await provider.GetOneAsync(id)).ShouldNotBeNull();
    }

    [Fact]
    public async Task UpdateAsync_TableDoesNotAllowUpdate_ReturnsFalse()
    {
        var (provider, receiver, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: false));
        var id = Guid.NewGuid();
        this.context.Entities.Add(new SqliteTestEntity { Id = id, Name = "locked" });
        await this.context.SaveChangesAsync();
        this.context.ChangeTracker.Clear();

        (await provider.UpdateAsync(new NamedModel(id, "changed"))).ShouldBeFalse();

        await provider.FlushNotificationsAsync();
        receiver.Updated.ShouldBeEmpty();
    }

    [Fact]
    public async Task UpdateAsync_UnknownId_ReturnsFalse()
    {
        var (provider, receiver, _) = this.CreateProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));

        (await provider.UpdateAsync(new NamedModel(Guid.NewGuid(), "ghost"))).ShouldBeFalse();

        await provider.FlushNotificationsAsync();
        receiver.Updated.ShouldBeEmpty();
    }

    [Fact]
    public async Task UpdateAsync_HookRejects_ReturnsFalseAndKeepsValues()
    {
        var (provider, receiver, table) = this.CreateHookedProvider(new TableConfig(deleteAllowed: true, updateAllowed: true));
        var id = await provider.AddAsync(new NamedModel(Guid.NewGuid(), "original"));
        this.context.ChangeTracker.Clear();
        table.AllowUpdate = _ => false;

        (await provider.UpdateAsync(new NamedModel(id, "replaced"))).ShouldBeFalse();

        await provider.FlushNotificationsAsync();
        receiver.Updated.ShouldBeEmpty();
        this.context.ChangeTracker.Clear();
        (await provider.GetOneAsync(id)).Name.ShouldBe("original");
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

    private (NamedModelDbProvider Provider, RecordingReceiver Receiver, HookedSqliteTable Table) CreateProvider(ITableConfig config)
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton(this.context);
        services.AddSingleton(sp => new SqliteTestEntityTable(sp, NullLogger.Instance, config));
        services.AddSingleton<NamedModelStateProvider>();
        services.AddSingleton<RecordingReceiver>();
        var serviceProvider = services.BuildServiceProvider();
        var provider = new NamedModelDbProvider(serviceProvider, serviceProvider.GetRequiredService<ILogger<NamedModelDbProvider>>());
        return (provider, serviceProvider.GetRequiredService<RecordingReceiver>(), null);
    }

    private (HookedDbProvider Provider, RecordingReceiver Receiver, HookedSqliteTable Table) CreateHookedProvider(ITableConfig config)
    {
        var table = new HookedSqliteTable(new ServiceCollection().AddSingleton(this.context).BuildServiceProvider(), NullLogger.Instance, config);
        var services = new ServiceCollection();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton(this.context);
        services.AddSingleton(table);
        services.AddSingleton<NamedModelStateProvider>();
        services.AddSingleton<RecordingReceiver>();
        var serviceProvider = services.BuildServiceProvider();
        var provider = new HookedDbProvider(serviceProvider, serviceProvider.GetRequiredService<ILogger<HookedDbProvider>>());
        return (provider, serviceProvider.GetRequiredService<RecordingReceiver>(), table);
    }
}

/// <summary>A provider over <see cref="HookedSqliteTable"/> so the test can drive the table's hooks.</summary>
internal sealed class HookedDbProvider : DbProvider<Guid, NamedModel, SqliteTestEntity, HookedSqliteTable, RecordingReceiver, NamedModelStateProvider>
{
    public HookedDbProvider(IServiceProvider serviceProvider, ILogger<HookedDbProvider> logger)
        : base(serviceProvider, logger)
    {
    }

    public override NamedModel Map(SqliteTestEntity entity) => new(entity.Id, entity.Name) { LastUpdated = entity.LastUpdated };

    public override SqliteTestEntity Map(NamedModel dataObject) => new() { Id = dataObject.Id, Name = dataObject.Name, LastUpdated = dataObject.LastUpdated };
}
