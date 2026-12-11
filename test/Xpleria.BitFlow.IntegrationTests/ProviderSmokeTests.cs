// -------------------------------------------------------------------------------
// <copyright file="ProviderSmokeTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.IntegrationTests;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using Testcontainers.MsSql;
using Testcontainers.MySql;
using Testcontainers.PostgreSql;
using Xpleria.BitFlow.EFCore;
using Xpleria.BitFlow.EFCore.Config;
using Xpleria.BitFlow.EFCore.Providers;
using Xpleria.BitFlow.Receivers;
using Xpleria.BitFlow.StateProviders;
using Xunit;

/// <summary>
/// A fact that is skipped when no Docker daemon running Linux containers answers (the database
/// images are Linux images; a Windows-containers daemon, as on GitHub's Windows runners, cannot
/// run them). Set <c>BITFLOW_REQUIRE_DOCKER=1</c> to
/// turn the skip into a failure (tools/gate.sh does this when Docker is running), so a slow
/// daemon cannot silently skip the suite.
/// </summary>
public sealed class DockerFactAttribute : FactAttribute
{
    private static readonly Lazy<bool> DockerAvailable = new(ProbeDocker);

    public DockerFactAttribute()
    {
        if (!DockerAvailable.Value && Environment.GetEnvironmentVariable("BITFLOW_REQUIRE_DOCKER") != "1")
        {
            this.Skip = "No Docker daemon with Linux containers (docker info timed out, failed or reported another OS type).";
        }
    }

    private static bool ProbeDocker()
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("docker", "info --format {{.OSType}}")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            });
            if (process is null)
            {
                return false;
            }

            // A missing daemon fails at once; the timeout only matters for a busy daemon
            // (for example while another target framework's test run starts its containers).
            if (!process.WaitForExit(30000))
            {
                process.Kill(entireProcessTree: true);
                return false;
            }

            return process.ExitCode == 0
                && string.Equals(process.StandardOutput.ReadToEnd().Trim(), "linux", StringComparison.OrdinalIgnoreCase);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}

public abstract class DatabaseFixture : IAsyncLifetime
{
    public abstract IDbSelector Selector { get; }

    public abstract string ConnectionString { get; }

    public abstract Task InitializeAsync();

    public abstract Task DisposeAsync();
}

public sealed class PostgreSqlFixture : DatabaseFixture
{
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public override IDbSelector Selector => new PostgreSqlSelector();

    public override string ConnectionString => this.container.GetConnectionString();

    public override Task InitializeAsync() => this.container.StartAsync();

    public override Task DisposeAsync() => this.container.DisposeAsync().AsTask();
}

public sealed class MySqlFixture : DatabaseFixture
{
    private readonly MySqlContainer container = new MySqlBuilder("mysql:8.4").Build();

    public override IDbSelector Selector => new MySqlSelector();

    public override string ConnectionString => this.container.GetConnectionString();

    public override Task InitializeAsync() => this.container.StartAsync();

    public override Task DisposeAsync() => this.container.DisposeAsync().AsTask();
}

public sealed class SqlServerFixture : DatabaseFixture
{
    private readonly MsSqlContainer container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public override IDbSelector Selector => new SqlServerSelector();

    public override string ConnectionString => new SqlConnectionStringBuilder(this.container.GetConnectionString()) { InitialCatalog = "BitFlowSmoke" }.ConnectionString;

    public override Task InitializeAsync() => this.container.StartAsync();

    public override Task DisposeAsync() => this.container.DisposeAsync().AsTask();
}

public sealed class PostgreSqlSmokeTests(PostgreSqlFixture fixture) : ProviderSmokeTests(fixture), IClassFixture<PostgreSqlFixture>;

public sealed class MySqlSmokeTests(MySqlFixture fixture) : ProviderSmokeTests(fixture), IClassFixture<MySqlFixture>;

public sealed class SqlServerSmokeTests(SqlServerFixture fixture) : ProviderSmokeTests(fixture), IClassFixture<SqlServerFixture>;

public abstract class ProviderSmokeTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private SmokeContext context;
    private ServiceProvider services;
    private string prefix;

    public async Task InitializeAsync()
    {
        var builder = new DbContextOptionsBuilder<SmokeContext>();
        fixture.Selector.SelectDatabase(builder, new DatabaseConfig(fixture.ConnectionString));
        this.context = new SmokeContext(builder.Options);
        await this.context.Database.EnsureCreatedAsync().ConfigureAwait(false);
        this.prefix = Guid.NewGuid().ToString("N");
    }

    public async Task DisposeAsync()
    {
        if (this.services is not null)
        {
            await this.services.DisposeAsync().ConfigureAwait(false);
        }
        else if (this.context is not null)
        {
            await this.context.DisposeAsync().ConfigureAwait(false);
        }
    }

    [DockerFact]
    public async Task AddAndGetOneRoundTrip()
    {
        var provider = this.CreateProvider();
        var id = await provider.AddAsync(this.Model("alpha")).ConfigureAwait(false);
        this.context.ChangeTracker.Clear();
        (await provider.GetOneAsync(id).ConfigureAwait(false))!.Name.ShouldBe(this.prefix + "alpha");
    }

    [DockerFact]
    public async Task QueryFiltersOrdersAndPagesInDatabase()
    {
        var provider = this.CreateProvider();
        foreach (var name in new[] { "keep-c", "drop", "keep-a", "keep-d", "keep-b" })
        {
            await provider.AddAsync(this.Model(name)).ConfigureAwait(false);
        }

        this.context.ChangeTracker.Clear();
        var prefix = this.prefix + "keep-";
        var result = await ToListAsync(provider.ExecuteQueryAsync(new QueryOptions<SmokeEntity>(
            Count: 2, Predicate: e => e.Name.StartsWith(prefix), OrderBy: q => q.OrderBy(e => e.Name), Skip: 1))).ConfigureAwait(false);
        result.Select(m => m.Name).ShouldBe(new[] { prefix + "b", prefix + "c" });
    }

    [DockerFact]
    public async Task DetachedUpdatePersists()
    {
        var provider = this.CreateProvider();
        var id = await provider.AddAsync(this.Model("before")).ConfigureAwait(false);
        this.context.ChangeTracker.Clear();
        (await provider.UpdateAsync(new SmokeModel(id, this.prefix + "after")).ConfigureAwait(false)).ShouldBeTrue();
        this.context.ChangeTracker.Clear();
        (await provider.GetOneAsync(id).ConfigureAwait(false))!.Name.ShouldBe(this.prefix + "after");
    }

    [DockerFact]
    public async Task DefaultDeleteRemovesRow()
    {
        var provider = this.CreateProvider();
        var id = await provider.AddAsync(this.Model("hard")).ConfigureAwait(false);
        this.context.ChangeTracker.Clear();
        (await provider.DeleteAsync(id).ConfigureAwait(false)).ShouldBeTrue();
        this.context.ChangeTracker.Clear();
        (await this.context.Entities.IgnoreQueryFilters().AnyAsync(e => e.Id == id).ConfigureAwait(false)).ShouldBeFalse();
    }

    [DockerFact]
    public async Task SoftDeleteKeepsRowButQueryFilterHidesIt()
    {
        var provider = this.CreateProvider(softDelete: true);
        var id = await provider.AddAsync(this.Model("soft")).ConfigureAwait(false);
        this.context.ChangeTracker.Clear();
        (await provider.DeleteAsync(id).ConfigureAwait(false)).ShouldBeTrue();
        this.context.ChangeTracker.Clear();
        (await provider.GetOneAsync(id).ConfigureAwait(false)).ShouldBeNull();
        (await this.context.Entities.IgnoreQueryFilters().SingleAsync(e => e.Id == id).ConfigureAwait(false)).IsDeleted.ShouldBeTrue();
    }

    [DockerFact]
    public async Task LastUpdatedIsComparedInUtc()
    {
        var provider = this.CreateProvider();
        var instant = new DateTime(2024, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        await provider.AddAsync(this.Model("old", instant.AddHours(-1))).ConfigureAwait(false);
        await provider.AddAsync(this.Model("new", instant.AddHours(1))).ConfigureAwait(false);
        this.context.ChangeTracker.Clear();
        var prefix = this.prefix;
        var result = await ToListAsync(provider.ExecuteQueryAsync(new QueryOptions<SmokeEntity>(
            LastUpdated: instant.ToLocalTime(), Predicate: e => e.Name.StartsWith(prefix)))).ConfigureAwait(false);
        result.ShouldHaveSingleItem().Name.ShouldBe(prefix + "new");
    }

    private static async Task<List<T>> ToListAsync<T>(IAsyncEnumerable<T> source)
    {
        var result = new List<T>();
        await foreach (var item in source.ConfigureAwait(false))
        {
            result.Add(item);
        }

        return result;
    }

    private SmokeModel Model(string name, DateTime? timestamp = null) => new(Guid.NewGuid(), this.prefix + name) { LastUpdated = timestamp ?? DateTime.UtcNow };

    private SmokeProvider CreateProvider(bool softDelete = false)
    {
        var registrations = new ServiceCollection();
        registrations.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        registrations.AddSingleton(this.context);
        registrations.AddSingleton(sp => new SmokeTable(sp, NullLogger.Instance, new TableConfig(deleteAllowed: true, updateAllowed: true, softDelete: softDelete)));
        registrations.AddSingleton<SmokeStateProvider>();
        registrations.AddSingleton<SmokeReceiver>();
        this.services = registrations.BuildServiceProvider();
        return new SmokeProvider(this.services, this.services.GetRequiredService<ILogger<SmokeProvider>>());
    }
}

public sealed class SmokeEntity : IEntity
{
    public Guid Id { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime LastUpdated { get; set; }

    public string Name { get; set; } = string.Empty;
}

public sealed class SmokeContext(DbContextOptions<SmokeContext> options) : DbContext(options)
{
    public DbSet<SmokeEntity> Entities => this.Set<SmokeEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SmokeEntity>();
        modelBuilder.ApplySoftDeleteQueryFilter();
        modelBuilder.SetDateTimeKind(DateTimeKind.Utc);
    }
}

public sealed class SmokeTable(IServiceProvider services, ILogger logger, ITableConfig config) : EntityTable<Guid, SmokeEntity, SmokeContext>(services, logger, config);

public sealed class SmokeModel(Guid id, string name) : DataModel<Guid>(id)
{
    public string Name { get; set; } = name;
}

public sealed class SmokeStateProvider(ILogger<ReadOnlyStateProvider<SmokeModel>> logger) : StateProvider<SmokeModel>(logger);

public sealed class SmokeReceiver : EmptyDataReceiver<SmokeModel>;

public sealed class SmokeProvider(IServiceProvider services, ILogger<SmokeProvider> logger)
    : DbProvider<Guid, SmokeModel, SmokeEntity, SmokeTable, SmokeReceiver, SmokeStateProvider>(services, logger)
{
    public override SmokeModel Map(SmokeEntity entity) => new(entity.Id, entity.Name) { LastUpdated = entity.LastUpdated };

    public override SmokeEntity Map(SmokeModel dataObject) => new() { Id = dataObject.Id, Name = dataObject.Name, LastUpdated = dataObject.LastUpdated };
}
