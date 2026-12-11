// -------------------------------------------------------------------------------
// <copyright file="EntityTableBehaviourTests.cs" company="Neil Patrao">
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
using Xunit;

/// <summary>
/// Behaviour of <see cref="EntityTable{TKey, TEntity, TDbContext}"/> against real SQLite: the add, delete, update and
/// query paths, their table-config guards, and the hook points that derived tables override.
/// </summary>
public sealed class EntityTableBehaviourTests : IAsyncLifetime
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
    public async Task AddAsync_NullEntity_IsIgnored()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));

        await table.AddAsync(null);

        (await table.SaveChangesAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task AddAsync_HookRejectsEntity_DoesNotSaveIt()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        table.AllowAdd = _ => false;

        await table.AddAsync(new SqliteTestEntity { Id = Guid.NewGuid(), Name = "rejected" });

        (await table.SaveChangesAsync()).ShouldBe(0);
        this.context.Entities.Count().ShouldBe(0);
    }

    [Fact]
    public async Task AddRangeAsync_NullEntities_Throws()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));

        await Should.ThrowAsync<ArgumentNullException>(() => table.AddRangeAsync(null, CancellationToken.None));
    }

    [Fact]
    public async Task AddRangeAsync_HookFiltersEntities_SavesOnlyAcceptedOnes()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        table.AllowAdd = e => e.Name != "skip";

        await table.AddRangeAsync(new[]
        {
            new SqliteTestEntity { Id = Guid.NewGuid(), Name = "keep-1" },
            new SqliteTestEntity { Id = Guid.NewGuid(), Name = "skip" },
            new SqliteTestEntity { Id = Guid.NewGuid(), Name = "keep-2" },
        });

        (await table.SaveChangesAsync()).ShouldBe(2);
    }

    [Fact]
    public async Task AddRangeAsync_HookRejectsEverything_SavesNothing()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        table.AllowAdd = _ => false;

        await table.AddRangeAsync(new[] { new SqliteTestEntity { Id = Guid.NewGuid(), Name = "x" } });

        (await table.SaveChangesAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task AddRangeAsync_WhenCancelled_Throws()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        var cancelled = new CancellationToken(canceled: true);

        await Should.ThrowAsync<OperationCanceledException>(() => table.AddRangeAsync(new[] { new SqliteTestEntity { Id = Guid.NewGuid() } }, cancelled));
    }

    [Fact]
    public void AsQueryable_IncludeRelatedEntities_InvokesIncludeOnlyWhenRequested()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));

        table.AsQueryable(new QueryOptions<SqliteTestEntity>(IncludeRelatedEntities: false));
        table.IncludeCalls.ShouldBe(0);

        table.AsQueryable(new QueryOptions<SqliteTestEntity>(IncludeRelatedEntities: true));
        table.IncludeCalls.ShouldBe(1);
    }

    [Fact]
    public async Task DeleteAsync_TableDoesNotAllowDelete_Throws()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: false, updateAllowed: true));

        await Should.ThrowAsync<InvalidOperationException>(() => table.DeleteAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task DeleteAsync_UnknownId_SavesNothing()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));

        await table.DeleteAsync(Guid.NewGuid());

        (await table.SaveChangesAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task DeleteAsync_HookRejects_KeepsTheEntity()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        var id = await this.SeedAsync(table, "kept");
        table.AllowDelete = _ => false;

        await table.DeleteAsync(id, softDelete: false);

        (await table.SaveChangesAsync()).ShouldBe(0);
        (await table.GetOneAsync(id)).ShouldNotBeNull();
    }

    [Fact]
    public async Task DeleteAsync_SoftDelete_MarksTheRowDeletedAndKeepsIt()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        var id = await this.SeedAsync(table, "archived");

        await table.DeleteAsync(id, softDelete: true);
        (await table.SaveChangesAsync()).ShouldBe(1);
        this.context.ChangeTracker.Clear();

        var row = await table.GetOneAsync(id);
        row.ShouldNotBeNull();
        row.IsDeleted.ShouldBeTrue();
    }

    [Fact]
    public async Task GetAllAsync_NoOptions_ReturnsNewestFirst()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        await this.SeedWithTimesAsync(table);

        var names = (await ToListAsync(table.GetAllAsync())).Select(e => e.Name).ToList();

        names.ShouldBe(new[] { "newest", "middle", "oldest" });
    }

    [Fact]
    public async Task GetAllAsync_OrderByOption_AppliesTheOrdering()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        await this.SeedWithTimesAsync(table);
        var options = new QueryOptions<SqliteTestEntity>(OrderBy: q => q.OrderBy(e => e.Name));

        var names = (await ToListAsync(table.GetAllAsync(options))).Select(e => e.Name).ToList();

        names.ShouldBe(new[] { "middle", "newest", "oldest" });
    }

    [Fact]
    public async Task GetAllAsync_LastUpdatedOption_ReturnsOnlyEntitiesNewerThanIt()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        var start = await this.SeedWithTimesAsync(table);
        var options = new QueryOptions<SqliteTestEntity>(LastUpdated: start.AddSeconds(1));

        var names = (await ToListAsync(table.GetAllAsync(options))).Select(e => e.Name).ToList();

        names.ShouldBe(new[] { "newest" });
    }

    [Fact]
    public async Task GetAllAsync_IncludeRelatedEntitiesOption_InvokesInclude()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        await this.SeedWithTimesAsync(table);

        await ToListAsync(table.GetAllAsync(new QueryOptions<SqliteTestEntity>(IncludeRelatedEntities: true)));

        table.IncludeCalls.ShouldBe(1);
    }

    [Fact]
    public async Task GetAllAsync_GetHook_TransformsEachReturnedEntity()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        await this.SeedWithTimesAsync(table);
        table.Transform = e => new SqliteTestEntity { Id = e.Id, Name = "mapped", LastUpdated = e.LastUpdated };

        var names = (await ToListAsync(table.GetAllAsync())).Select(e => e.Name).Distinct().ToList();

        names.ShouldBe(new[] { "mapped" });
    }

    [Fact]
    public async Task GetOneAsync_IncludeRelatedEntities_InvokesInclude()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        var id = await this.SeedAsync(table, "one");

        await table.GetOneAsync(id, new QueryOptions<SqliteTestEntity>(IncludeRelatedEntities: true));

        table.IncludeCalls.ShouldBe(1);
    }

    [Fact]
    public async Task GetOneAsync_GetHook_ReturnsTransformedEntity()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        var id = await this.SeedAsync(table, "original");
        table.Transform = e => new SqliteTestEntity { Id = e.Id, Name = "transformed", LastUpdated = e.LastUpdated };

        (await table.GetOneAsync(id)).Name.ShouldBe("transformed");
    }

    [Fact]
    public async Task UpdateAsync_TableDoesNotAllowUpdate_Throws()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: false));

        await Should.ThrowAsync<InvalidOperationException>(() => table.UpdateAsync(new SqliteTestEntity { Id = Guid.NewGuid() }));
    }

    [Fact]
    public async Task UpdateAsync_NullEntity_IsIgnored()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));

        await table.UpdateAsync(null);

        (await table.SaveChangesAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task UpdateAsync_UnknownId_SavesNothing()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));

        await table.UpdateAsync(new SqliteTestEntity { Id = Guid.NewGuid(), Name = "ghost" });

        (await table.SaveChangesAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task UpdateAsync_UpdateHookRejects_KeepsStoredValues()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        var id = await this.SeedAsync(table, "before");
        this.context.ChangeTracker.Clear();
        table.AllowUpdate = _ => false;

        await table.UpdateAsync(new SqliteTestEntity { Id = id, Name = "after" });

        (await table.SaveChangesAsync()).ShouldBe(0);
        this.context.ChangeTracker.Clear();
        (await table.GetOneAsync(id)).Name.ShouldBe("before");
    }

    [Fact]
    public async Task UpdateAsync_WithTheTrackedInstance_PersistsItsChanges()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        var id = await this.SeedAsync(table, "same");
        var tracked = await table.GetOneAsync(id);
        tracked.Name = "changed-in-place";

        await table.UpdateAsync(tracked);

        (await table.SaveChangesAsync()).ShouldBe(1);
        this.context.ChangeTracker.Clear();
        (await table.GetOneAsync(id)).Name.ShouldBe("changed-in-place");
    }

    [Fact]
    public void AsQueryable_PredicateSkipAndCount_AreTranslatedToSql()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));

        var sql = table.AsQueryable(new QueryOptions<SqliteTestEntity>(
            Count: 2,
            Skip: 1,
            Predicate: e => e.Name == "even",
            OrderBy: q => q.OrderBy(e => e.Name))).ToQueryString();

        sql.ShouldContain("WHERE");
        sql.ShouldContain("ORDER BY");
        sql.ShouldContain("LIMIT");
        sql.ShouldContain("OFFSET");
    }

    [Fact]
    public async Task GetAllAsync_SkipAndCount_ReturnTheRequestedPage()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        foreach (var name in new[] { "a", "b", "c", "d", "e" })
        {
            await this.SeedAsync(table, name);
        }

        var page = await ToListAsync(table.GetAllAsync(new QueryOptions<SqliteTestEntity>(
            Count: 2,
            Skip: 2,
            OrderBy: q => q.OrderBy(e => e.Name))));

        page.Select(e => e.Name).ShouldBe(new[] { "c", "d" });
    }

    [Fact]
    public async Task GetAllAsync_QueryOption_ComposesAfterThePredicate()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        foreach (var name in new[] { "keep-b", "keep-a", "drop" })
        {
            await this.SeedAsync(table, name);
        }

        var result = await ToListAsync(table.GetAllAsync(new QueryOptions<SqliteTestEntity>(
            Predicate: e => e.Name.StartsWith("keep"),
            Query: q => q.OrderBy(e => e.Name))));

        result.Select(e => e.Name).ShouldBe(new[] { "keep-a", "keep-b" });
    }

    [Fact]
    public async Task GetAllAsync_AsNoTracking_DoesNotTrackTheResults()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        await this.SeedAsync(table, "one");
        this.context.ChangeTracker.Clear();

        var untracked = await ToListAsync(table.GetAllAsync(new QueryOptions<SqliteTestEntity>(AsNoTracking: true)));
        this.context.ChangeTracker.Entries().ShouldBeEmpty();

        var tracked = await ToListAsync(table.GetAllAsync());
        untracked.ShouldHaveSingleItem();
        this.context.Entry(tracked.Single()).State.ShouldBe(EntityState.Unchanged);
    }

    [Fact]
    public async Task UpdateAsync_AsNoTrackingOption_StillPersistsTheUpdate()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        var id = await this.SeedAsync(table, "before");
        this.context.ChangeTracker.Clear();

        await table.UpdateAsync(new SqliteTestEntity { Id = id, Name = "after" }, new QueryOptions<SqliteTestEntity>(AsNoTracking: true));
        (await table.SaveChangesAsync()).ShouldBe(1);

        this.context.ChangeTracker.Clear();
        (await table.GetOneAsync(id)).Name.ShouldBe("after");
    }

    [Fact]
    public async Task DeleteAsync_Options_ArePassedToTheDeleteHook()
    {
        var table = this.CreateTable(new TableConfig(deleteAllowed: true, updateAllowed: true));
        var id = await this.SeedAsync(table, "gone");
        var options = new QueryOptions<SqliteTestEntity>(IncludeRelatedEntities: true);

        await table.DeleteAsync(id, softDelete: false, options);

        table.LastDeleteOptions.ShouldBeSameAs(options);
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

    private HookedSqliteTable CreateTable(ITableConfig config)
    {
        var services = new ServiceCollection();
        services.AddSingleton(this.context);
        return new HookedSqliteTable(services.BuildServiceProvider(), NullLogger.Instance, config);
    }

    private async Task<Guid> SeedAsync(HookedSqliteTable table, string name)
    {
        var id = Guid.NewGuid();
        await table.AddAsync(new SqliteTestEntity { Id = id, Name = name });
        await table.SaveChangesAsync();
        this.context.ChangeTracker.Clear();
        return id;
    }

    private async Task<DateTime> SeedWithTimesAsync(HookedSqliteTable table)
    {
        var start = DateTime.UtcNow;
        await table.AddAsync(new SqliteTestEntity { Id = Guid.NewGuid(), Name = "oldest", LastUpdated = start });
        await table.AddAsync(new SqliteTestEntity { Id = Guid.NewGuid(), Name = "middle", LastUpdated = start.AddSeconds(1) });
        await table.AddAsync(new SqliteTestEntity { Id = Guid.NewGuid(), Name = "newest", LastUpdated = start.AddSeconds(2) });
        await table.SaveChangesAsync();
        this.context.ChangeTracker.Clear();
        return start;
    }
}

/// <summary>
/// An SQLite-backed table whose hooks are controlled by the test: each hook either delegates to the base
/// behaviour or applies a predicate or transform set by the test.
/// </summary>
internal sealed class HookedSqliteTable : EntityTable<Guid, SqliteTestEntity, SqliteTestDbContext>
{
    public HookedSqliteTable(IServiceProvider serviceProvider, ILogger logger, ITableConfig tableConfig)
        : base(serviceProvider, logger, tableConfig)
    {
    }

    public Func<SqliteTestEntity, bool> AllowAdd { get; set; } = _ => true;

    public Func<SqliteTestEntity, bool> AllowDelete { get; set; } = _ => true;

    public Func<SqliteTestEntity, bool> AllowUpdate { get; set; } = _ => true;

    public Func<SqliteTestEntity, SqliteTestEntity> Transform { get; set; } = e => e;

    public int IncludeCalls { get; private set; }

    public QueryOptions<SqliteTestEntity> LastDeleteOptions { get; private set; }

    protected override IQueryable<SqliteTestEntity> Include(IQueryable<SqliteTestEntity> dbSet)
    {
        this.IncludeCalls++;
        return dbSet;
    }

    protected override Task<bool> AddHookAsync(SqliteTestEntity entity, CancellationToken cancellationToken) =>
        Task.FromResult(this.AllowAdd(entity));

    protected override Task<IEnumerable<SqliteTestEntity>> AddRangeHookAsync(IEnumerable<SqliteTestEntity> entityList, CancellationToken cancellationToken) =>
        Task.FromResult(entityList.Where(this.AllowAdd));

    protected override Task<bool> DeleteHookAsync(SqliteTestEntity entity, bool softDelete, QueryOptions<SqliteTestEntity> options, CancellationToken cancellationToken)
    {
        this.LastDeleteOptions = options;
        return Task.FromResult(this.AllowDelete(entity));
    }

    protected override Task<SqliteTestEntity> GetHookAsync(SqliteTestEntity entity, CancellationToken cancellationToken) =>
        Task.FromResult(this.Transform(entity));

    protected override Task<bool> UpdateHookAsync(SqliteTestEntity trackedEntity, SqliteTestEntity newEntity, CancellationToken cancellationToken) =>
        this.AllowUpdate(newEntity)
            ? base.UpdateHookAsync(trackedEntity, newEntity, cancellationToken)
            : Task.FromResult(false);
}
