// -------------------------------------------------------------------------------
// <copyright file="ProviderAndStateTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using Xpleria.BitFlow.Providers;
using Xpleria.BitFlow.Receivers;
using Xpleria.BitFlow.StateProviders;
using Xunit;

public class ProviderAndStateTests
{
    [Fact]
    public async Task StateProvider_ExecutesSafely_AndTracksInitialization()
    {
        var provider = new TestStateProvider(NullLogger<ReadOnlyStateProvider<TestModel>>.Instance);
        var sawLock = false;

        await provider.ExecuteThreadSafeAsync(() =>
        {
            sawLock = true;
            return Task.CompletedTask;
        });
        await provider.InitAsync(() =>
        {
            sawLock = true;
            return Task.CompletedTask;
        });

        sawLock.ShouldBeTrue();
        provider.StateVariablesInitialized.ShouldBeTrue();
    }

    [Fact]
    public async Task EmptyReceivers_DoNothing()
    {
        var readOnlyReceiver = new EmptyReadOnlyDataReceiver<TestModel>();
        var receiver = new EmptyDataReceiver<TestModel>();
        var items = new List<TestModel> { new TestModel(1), new TestModel(2) };

        await readOnlyReceiver.AddedAsync(items[0]);
        await readOnlyReceiver.AddedRangeAsync(items);
        await readOnlyReceiver.InitialListAsync(items);
        await receiver.DeletedAsync(items[1]);
        await receiver.UpdatedAsync(items[0]);
    }

    [Fact]
    public async Task StateProvider_AsyncMethods_ExecuteAndReturnValues()
    {
        var provider = new TestStateProvider(NullLogger<ReadOnlyStateProvider<TestModel>>.Instance);
        var called = false;

        await provider.ExecuteThreadSafeAsync(async () =>
        {
            called = true;
            await Task.Delay(5);
        });

        var result = await provider.ExecuteThreadSafeAsync(async () =>
        {
            await Task.Delay(5);
            return new TestModel(7);
        });

        called.ShouldBeTrue();
        result.Id.ShouldBe(7);
    }

    [Fact]
    public async Task MemoryReadOnlyDataProvider_Adds_AndFilters_Data()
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

        (await ToListAsync(provider.GetAllAsync())).Count.ShouldBe(2);
        (await ToListAsync(provider.ExecuteQueryAsync(new DataQueryOptions<TestModel>(Predicate: x => x.Id > 10)))).Single().Id.ShouldBe(20);
        (await provider.AddRangeAsync(new[] { new TestModel(30), new TestModel(40) })).ShouldBe(2);
        (await ToListAsync(provider.GetAllAsync())).Count.ShouldBe(4);
    }

    [Fact]
    public async Task MemoryDataProvider_UpdateAndDelete_NotifyStateAndReceivers()
    {
        var stateProvider = new TestStateProvider(NullLogger<ReadOnlyStateProvider<TestModel>>.Instance);
        var receiver = new TestReceiver();
        var services = new ServiceCollection();
        services.AddTransient(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddTransient<TestDataStore>();
        services.AddSingleton(stateProvider);
        services.AddSingleton(receiver);
        var serviceProvider = services.BuildServiceProvider();

        var provider = new TestMemoryDataProvider(serviceProvider, NullLogger<TestMemoryDataProvider>.Instance);
        var original = new TestModel(9);

        await provider.AddAsync(original);
        await provider.UpdateAsync(new TestModel(9));
        await provider.DeleteAsync(9);

        (await provider.GetOneAsync(9)).ShouldBeNull();
        provider.TestStateProvider.UpdatedCalls.ShouldBe(1);
        provider.TestStateProvider.DeletedCalls.ShouldBe(1);
        provider.TestStateProvider.AddedCalls.ShouldBe(1);
        provider.TestStateProvider.AddedRangeCalls.ShouldBe(0);
        await provider.FlushNotificationsAsync();
        provider.Receiver.UpdatedCalls.ShouldBe(1);
        provider.Receiver.DeletedCalls.ShouldBe(1);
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
