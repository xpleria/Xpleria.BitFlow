// -------------------------------------------------------------------------------
// <copyright file="AsyncMigrationRegressionTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using System;
using System.Collections.Generic;
using System.Diagnostics;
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

/// <summary>
/// Regression tests for defects found in review of the async migration: the non-reentrant
/// <c>SemaphoreSlim</c> gate, the terminal <c>Flush</c> contract, and the query overload surface.
/// </summary>
public class AsyncMigrationRegressionTests
{
    private static readonly TimeSpan DeadlockTimeout = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task StateProvider_NestedExecuteThreadSafe_DoesNotDeadlock()
    {
        var provider = new TestStateProvider(NullLogger<ReadOnlyStateProvider<TestModel>>.Instance);

        var nested = provider.ExecuteThreadSafeAsync(async () =>
        {
            await provider.ExecuteThreadSafeAsync(async () => await Task.Yield());
        });

        var winner = await Task.WhenAny(nested, Task.Delay(DeadlockTimeout));

        (winner == nested).ShouldBeTrue("nested ExecuteThreadSafeAsync deadlocked on the non-reentrant gate");
        await nested;
    }

    [Fact]
    public async Task StateProvider_NestedExecuteThreadSafeGeneric_DoesNotDeadlock()
    {
        var provider = new TestStateProvider(NullLogger<ReadOnlyStateProvider<TestModel>>.Instance);

        var nested = provider.ExecuteThreadSafeAsync(() => provider.ExecuteThreadSafeAsync(async () => await Task.FromResult(42)));

        var winner = await Task.WhenAny(nested, Task.Delay(DeadlockTimeout));

        (winner == nested).ShouldBeTrue("nested generic ExecuteThreadSafeAsync deadlocked on the non-reentrant gate");
        (await nested).ShouldBe(42);
    }

    [Fact]
    public async Task AddQueueProcessor_FlushIsTerminal_AndDrainsOnDispose()
    {
        MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider> provider = null;
        var services = new ServiceCollection();
        services.AddTransient(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddTransient<TestDataStore>();
        services.AddTransient<TestReadOnlyStateProvider>(_ => new TestReadOnlyStateProvider(NullLogger<ReadOnlyStateProvider<TestModel>>.Instance));
        services.AddTransient<TestReadOnlyReceiver>(_ => new TestReadOnlyReceiver());
        services.AddTransient<MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>>(_ => provider!);
        var serviceProvider = services.BuildServiceProvider();

        provider = new MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>(
            serviceProvider,
            NullLogger<MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>>.Instance);

        var processor = new AddQueueProcessor<int, TestModel, MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>, TestReadOnlyStateProvider>(
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<AddQueueProcessor<int, TestModel, MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>, TestReadOnlyStateProvider>>.Instance);

        processor.EnqueueAdd(new TestModel(1));
        processor.EnqueueAdd(new TestModel(2));
        processor.Flush();

        // After Flush the queue must reject new items loudly rather than silently dropping them.
        Should.Throw<InvalidOperationException>(() => processor.EnqueueAdd(new TestModel(3)));

        // DisposeAsync must drain the buffered items, not cancel them away.
        await processor.DisposeAsync();

        var persisted = await ToListAsync(provider.GetAllAsync());
        persisted.Count.ShouldBe(2);
        persisted.Select(m => m.Id).OrderBy(id => id).ShouldBe(new[] { 1, 2 });
    }

    [Fact]
    public async Task MemoryReadOnlyDataProvider_ExecuteQueryAsync_FuncFilters()
    {
        var logger = NullLogger<MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>>.Instance;
        var services = new ServiceCollection();
        services.AddTransient(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddTransient<TestDataStore>();
        services.AddTransient<TestReadOnlyStateProvider>(_ => new TestReadOnlyStateProvider(NullLogger<ReadOnlyStateProvider<TestModel>>.Instance));
        services.AddTransient<TestReadOnlyReceiver>(_ => new TestReadOnlyReceiver());
        var serviceProvider = services.BuildServiceProvider();
        var provider = new MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>(serviceProvider, logger);

        await provider.AddAsync(new TestModel(10));
        await provider.AddAsync(new TestModel(20));

        var result = await ToListAsync(provider.ExecuteQueryAsync(new DataQueryOptions<TestModel>(Query: values => values.Where(m => m.Id > 10))));

        result.ShouldHaveSingleItem().Id.ShouldBe(20);
    }

    [Fact]
    public async Task AddQueueProcessor_DisposeAsync_IsBounded_WhenProviderWriteHangs()
    {
        HangingAddProvider provider = null;
        var services = new ServiceCollection();
        services.AddTransient(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddTransient<TestDataStore>();
        services.AddTransient<TestReadOnlyStateProvider>(_ => new TestReadOnlyStateProvider(NullLogger<ReadOnlyStateProvider<TestModel>>.Instance));
        services.AddTransient<TestReadOnlyReceiver>(_ => new TestReadOnlyReceiver());
        services.AddTransient<HangingAddProvider>(_ => provider);
        var serviceProvider = services.BuildServiceProvider();
        provider = new HangingAddProvider(
            serviceProvider,
            NullLogger<MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>>.Instance);

        var processor = new AddQueueProcessor<int, TestModel, HangingAddProvider, TestReadOnlyStateProvider>(
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<AddQueueProcessor<int, TestModel, HangingAddProvider, TestReadOnlyStateProvider>>.Instance)
        {
            DrainTimeout = TimeSpan.FromMilliseconds(200),
        };

        processor.EnqueueAdd(new TestModel(1));

        var dispose = processor.DisposeAsync().AsTask();
        var winner = await Task.WhenAny(dispose, Task.Delay(TimeSpan.FromSeconds(10)));

        (winner == dispose).ShouldBeTrue("DisposeAsync hung: a blocked batch write was never interrupted");
        await dispose;
    }

    [Fact]
    public async Task AddQueueProcessor_SetCancellationToken_IsHonouredPromptly()
    {
        TokenHonoringHangingProvider provider = null;
        var services = new ServiceCollection();
        services.AddTransient(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddTransient<TestDataStore>();
        services.AddTransient<TestReadOnlyStateProvider>(_ => new TestReadOnlyStateProvider(NullLogger<ReadOnlyStateProvider<TestModel>>.Instance));
        services.AddTransient<TestReadOnlyReceiver>(_ => new TestReadOnlyReceiver());
        services.AddTransient<TokenHonoringHangingProvider>(_ => provider);
        var serviceProvider = services.BuildServiceProvider();
        provider = new TokenHonoringHangingProvider(
            serviceProvider,
            NullLogger<MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>>.Instance);

        var processor = new AddQueueProcessor<int, TestModel, TokenHonoringHangingProvider, TestReadOnlyStateProvider>(
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<AddQueueProcessor<int, TestModel, TokenHonoringHangingProvider, TestReadOnlyStateProvider>>.Instance)
        {
            DrainTimeout = TimeSpan.FromSeconds(10),
        };

        using var external = new CancellationTokenSource();
        processor.SetCancellationToken(external.Token);
        processor.EnqueueAdd(new TestModel(1));

        // Let the consumer reach the batch write, which blocks until its token is cancelled.
        await Task.Delay(300);
        await external.CancelAsync();

        var stopwatch = Stopwatch.StartNew();
        await processor.DisposeAsync();
        stopwatch.Stop();

        stopwatch.Elapsed.ShouldBeLessThan(
            TimeSpan.FromSeconds(5),
            "host cancellation did not reach the pending batch write: SetCancellationToken is not linked");
    }

    private static async Task<List<T>> ToListAsync<T>(IAsyncEnumerable<T> source)
    {
        var result = new List<T>();
        await foreach (var item in source)
        {
            result.Add(item);
        }

        return result;
    }
}
