// -------------------------------------------------------------------------------
// <copyright file="SqliteEntityTableTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using System;
using System.Collections.Generic;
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
/// The Phase D acceptance gate from the async migration playbook: <see cref="EntityTable{TKey, TEntity, TDbContext}"/>
/// exercised against a real (in-memory) SQLite database rather than the EF in-memory provider.
/// </summary>
public class SqliteEntityTableTests
{
    [Fact]
    public async Task EntityTable_Crud_RoundTrips_AgainstSqlite()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<SqliteTestDbContext>().UseSqlite(connection).Options;
        var context = new SqliteTestDbContext(options);
        context.Database.EnsureCreated();

        var services = new ServiceCollection();
        services.AddTransient(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton(context);
        var serviceProvider = services.BuildServiceProvider();

        var table = new SqliteTestEntityTable(serviceProvider, NullLogger.Instance, new TableConfig(deleteAllowed: true, updateAllowed: true));
        var id = Guid.NewGuid();

        // Add + SaveChanges
        await table.AddAsync(new SqliteTestEntity { Id = id, Name = "alpha", LastUpdated = DateTime.UtcNow });
        (await table.SaveChangesAsync()).ShouldBe(1);

        // GetOne
        var fetched = await table.GetOneAsync(id);
        fetched.ShouldNotBeNull();
        fetched.Name.ShouldBe("alpha");

        // Update + SaveChanges
        fetched.Name = "beta";
        await table.UpdateAsync(fetched);
        (await table.SaveChangesAsync()).ShouldBe(1);
        var updated = await table.GetOneAsync(id);
        updated.ShouldNotBeNull();
        updated.Name.ShouldBe("beta");

        // Streaming read via IAsyncEnumerable
        var all = new List<SqliteTestEntity>();
        await foreach (var entity in table.GetAllAsync())
        {
            all.Add(entity);
        }

        all.ShouldHaveSingleItem().Id.ShouldBe(id);

        // Hard delete + SaveChanges
        await table.DeleteAsync(id, softDelete: false);
        (await table.SaveChangesAsync()).ShouldBe(1);
        (await table.GetOneAsync(id)).ShouldBeNull();
    }

    [Fact]
    public async Task EntityTable_AddAsync_RespectsCancellation()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<SqliteTestDbContext>().UseSqlite(connection).Options;
        var context = new SqliteTestDbContext(options);
        context.Database.EnsureCreated();

        var services = new ServiceCollection();
        services.AddTransient(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton(context);
        var serviceProvider = services.BuildServiceProvider();

        var table = new SqliteTestEntityTable(serviceProvider, NullLogger.Instance, new TableConfig(deleteAllowed: true, updateAllowed: true));
        var cancelled = new CancellationToken(canceled: true);

        await Should.ThrowAsync<OperationCanceledException>(
            () => table.AddAsync(new SqliteTestEntity { Id = Guid.NewGuid(), Name = "gamma" }, cancelled));
    }
}

/// <summary>An entity table over the SQLite-backed test context.</summary>
internal sealed class SqliteTestEntityTable : EntityTable<Guid, SqliteTestEntity, SqliteTestDbContext>
{
    public SqliteTestEntityTable(IServiceProvider serviceProvider, ILogger logger, ITableConfig tableConfig)
        : base(serviceProvider, logger, tableConfig)
    {
    }
}

/// <summary>A minimal entity for the SQLite round-trip.</summary>
internal sealed class SqliteTestEntity : IEntity<Guid>
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public bool IsDeleted { get; set; }

    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;

    public string Name { get; set; } = string.Empty;
}

/// <summary>A DbContext backed by a caller-supplied SQLite connection.</summary>
internal sealed class SqliteTestDbContext : DbContext
{
    public SqliteTestDbContext(DbContextOptions<SqliteTestDbContext> options)
        : base(options)
    {
    }

    public DbSet<SqliteTestEntity> Entities => this.Set<SqliteTestEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SqliteTestEntity>();
    }
}
