// -------------------------------------------------------------------------------
// <copyright file="MemoryReadOnlyDataProviderTests.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using Xpleria.BitFlow.Providers;
using Xpleria.BitFlow.StateProviders;
using Xunit;

public sealed class MemoryReadOnlyDataProviderTests
{
    [Fact]
    public async Task ExecuteQueryAsync_AppliesTheQueryToStoredItems()
    {
        var (provider, _) = Create();
        await provider.AddRangeAsync(new[] { new TestModel(1), new TestModel(2), new TestModel(3) });

        var result = await ToListAsync(provider.ExecuteQueryAsync(items => items.Where(x => x.Id > 1)));

        result.Select(x => x.Id).OrderBy(id => id).ToList().ShouldBe(new[] { 2, 3 });
    }

    [Fact]
    public async Task ExecuteQueryAsync_NullQuery_ReturnsNothing()
    {
        var (provider, _) = Create();
        await provider.AddAsync(new TestModel(1));

        var result = await ToListAsync(provider.ExecuteQueryAsync(null));

        result.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetAllAsync_WhenCancelled_Throws()
    {
        var (provider, _) = Create();
        await provider.AddAsync(new TestModel(1));
        var cancelled = new CancellationToken(canceled: true);

        await Should.ThrowAsync<OperationCanceledException>(() => ToListAsync(provider.GetAllAsync(cancelled)));
    }

    [Fact]
    public async Task WhereAsync_WhenCancelled_Throws()
    {
        var (provider, _) = Create();
        await provider.AddAsync(new TestModel(1));
        var cancelled = new CancellationToken(canceled: true);

        await Should.ThrowAsync<OperationCanceledException>(() => ToListAsync(provider.WhereAsync(x => x.Id > 0, cancelled)));
    }

    [Fact]
    public async Task InitializeStateVariablesAsync_RunsOnceAndMarksStateInitialized()
    {
        var (provider, state) = Create();

        await provider.InitializeAsync();
        await provider.InitializeAsync();

        provider.InitCalls.ShouldBe(1);
        state.StateVariablesInitialized.ShouldBeTrue();
    }

    [Fact]
    public void Constructor_NullServiceProvider_Throws()
    {
        var logger = NullLogger<MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>>.Instance;

        Should.Throw<ArgumentNullException>(() => new StateInitProbe(null, logger));
    }

    [Fact]
    public void Constructor_NullLogger_Throws()
    {
        var services = CreateServices(out _);

        Should.Throw<ArgumentNullException>(() => new StateInitProbe(services, null));
    }

    private static (StateInitProbe Provider, TestReadOnlyStateProvider State) Create()
    {
        var services = CreateServices(out _);
        var state = services.GetRequiredService<TestReadOnlyStateProvider>();
        var provider = new StateInitProbe(services, NullLogger<MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>>.Instance);
        return (provider, state);
    }

    private static IServiceProvider CreateServices(out TestReadOnlyReceiver receiver)
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<TestDataStore>();
        services.AddSingleton(new TestReadOnlyStateProvider(NullLogger<ReadOnlyStateProvider<TestModel>>.Instance));
        receiver = new TestReadOnlyReceiver();
        services.AddSingleton(receiver);
        return services.BuildServiceProvider();
    }

    /// <typeparam name="T">The type parameter T.</typeparam>
    private static async Task<List<T>> ToListAsync<T>(IAsyncEnumerable<T> source)
    {
        var list = new List<T>();
        await foreach (var item in source)
        {
            list.Add(item);
        }

        return list;
    }
}

/// <summary>Exposes the state-variable initialisation hook of the read-only provider base.</summary>
internal sealed class StateInitProbe : MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>
{
    public StateInitProbe(IServiceProvider serviceProvider, ILogger<MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>> logger)
        : base(serviceProvider, logger)
    {
    }

    public int InitCalls { get; private set; }

    public Task InitializeAsync(CancellationToken cancellationToken = default) => this.InitializeStateVariablesAsync(cancellationToken);

    protected override void InitializeStateVariables() => this.InitCalls++;
}
