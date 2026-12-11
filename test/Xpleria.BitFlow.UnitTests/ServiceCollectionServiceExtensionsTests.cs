// -------------------------------------------------------------------------------
// <copyright file="ServiceCollectionServiceExtensionsTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xpleria.BitFlow.EFCore;
using Xpleria.BitFlow.EFCore.Config;
using Xpleria.BitFlow.EFCore.DependencyInjection;
using Xunit;

/// <summary>The <c>AddDbContext</c> registration helpers: which config and selector are resolved, and the failure modes.</summary>
public sealed class ServiceCollectionServiceExtensionsTests
{
    [Fact]
    public void AddDbContext_WithConfigAndSelector_ResolvesContextUsingTheSelectedDatabase()
    {
        var selector = new InMemorySelector();
        var services = new ServiceCollection();
        services.AddSingleton<IDatabaseConfig>(new DatabaseConfig("tenant-a"));
        services.AddSingleton<IDbSelector>(selector);
        services.AddDbContext<SelectorTestDbContext>(builder => new SelectorTestDbContext(builder.Options));

        using var scope = services.BuildServiceProvider().CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SelectorTestDbContext>();

        context.Database.ProviderName.ShouldBe("Microsoft.EntityFrameworkCore.InMemory");
        selector.LastConnectionString.ShouldBe("tenant-a");
    }

    [Fact]
    public void AddDbContext_WithCustomConfigType_ResolvesThatConfig()
    {
        var selector = new InMemorySelector();
        var services = new ServiceCollection();
        services.AddSingleton<CustomDbConfig>();
        services.AddSingleton<IDbSelector>(selector);
        services.AddDbContext<SelectorTestDbContext, CustomDbConfig>(builder => new SelectorTestDbContext(builder.Options));

        using var scope = services.BuildServiceProvider().CreateScope();
        scope.ServiceProvider.GetRequiredService<SelectorTestDbContext>();

        selector.LastConnectionString.ShouldBe("custom-config");
    }

    [Fact]
    public void AddDbContext_WithCustomSelectorType_ResolvesThatSelector()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IDatabaseConfig>(new DatabaseConfig("tenant-b"));
        services.AddSingleton<InMemorySelector>();
        services.AddDbContext<SelectorTestDbContext, IDatabaseConfig, InMemorySelector>(builder => new SelectorTestDbContext(builder.Options));

        using var scope = services.BuildServiceProvider().CreateScope();
        scope.ServiceProvider.GetRequiredService<SelectorTestDbContext>();

        scope.ServiceProvider.GetRequiredService<InMemorySelector>().LastConnectionString.ShouldBe("tenant-b");
    }

    [Fact]
    public void AddDbContext_ReturnsTheSameServiceCollection()
    {
        var services = new ServiceCollection();

        var result = services.AddDbContext<SelectorTestDbContext>(builder => new SelectorTestDbContext(builder.Options));

        ReferenceEquals(result, services).ShouldBeTrue();
    }

    [Fact]
    public void AddDbContext_IsScoped_ProvidesADifferentContextPerScope()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IDatabaseConfig>(new DatabaseConfig("scoped"));
        services.AddSingleton<IDbSelector>(new InMemorySelector());
        services.AddDbContext<SelectorTestDbContext>(builder => new SelectorTestDbContext(builder.Options));
        var provider = services.BuildServiceProvider();

        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        first.ServiceProvider.GetRequiredService<SelectorTestDbContext>()
            .ShouldNotBeSameAs(second.ServiceProvider.GetRequiredService<SelectorTestDbContext>());
    }

    [Fact]
    public void AddDbContext_NoConfigRegistered_ThrowsNamingTheMissingConfig()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IDbSelector>(new InMemorySelector());
        services.AddDbContext<SelectorTestDbContext>(builder => new SelectorTestDbContext(builder.Options));
        using var scope = services.BuildServiceProvider().CreateScope();

        var exception = Should.Throw<InvalidOperationException>(() => scope.ServiceProvider.GetRequiredService<SelectorTestDbContext>());

        exception.Message.ShouldContain(nameof(IDatabaseConfig));
    }

    [Fact]
    public void AddDbContext_NoSelectorRegistered_ThrowsNamingTheMissingSelector()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IDatabaseConfig>(new DatabaseConfig("no-selector"));
        services.AddDbContext<SelectorTestDbContext>(builder => new SelectorTestDbContext(builder.Options));
        using var scope = services.BuildServiceProvider().CreateScope();

        var exception = Should.Throw<InvalidOperationException>(() => scope.ServiceProvider.GetRequiredService<SelectorTestDbContext>());

        exception.Message.ShouldContain(nameof(IDbSelector));
    }
}

/// <summary>A selector that records the connection string it was given and uses the EF Core in-memory provider.</summary>
internal sealed class InMemorySelector : IDbSelector
{
    public string LastConnectionString { get; private set; }

    public Action<DbContextOptionsBuilder, IDatabaseConfig> SelectDatabase => this.Select;

    private void Select(DbContextOptionsBuilder builder, IDatabaseConfig config)
    {
        this.LastConnectionString = config.ConnectionString;
        builder.UseInMemoryDatabase(config.ConnectionString);
    }
}

/// <summary>A second config type, to exercise the overload that takes the config type as a type argument.</summary>
internal sealed class CustomDbConfig : IDatabaseConfig
{
    public string ConnectionString { get; set; } = "custom-config";
}

/// <summary>A context that only needs to accept options.</summary>
internal sealed class SelectorTestDbContext : DbContext
{
    public SelectorTestDbContext(DbContextOptions options)
        : base(options)
    {
    }
}
