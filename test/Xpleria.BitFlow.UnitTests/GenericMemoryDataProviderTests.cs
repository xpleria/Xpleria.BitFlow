// -------------------------------------------------------------------------------
// <copyright file="GenericMemoryDataProviderTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using Xpleria.BitFlow.Providers;
using Xpleria.BitFlow.Receivers;
using Xpleria.BitFlow.StateProviders;
using Xpleria.BitFlow.Stores;
using Xunit;

public sealed class GenericMemoryDataProviderTests
{
    [Fact]
    public async Task AddAsync_IndexedItem_ReturnsItsIdAndNotifiesState()
    {
        var (provider, state, _) = Create();

        var id = await provider.AddAsync(new TestModel(3));

        id.ShouldBe(3);
        (await provider.GetOneAsync(3)).ShouldNotBeNull();
        state.AddedCalls.ShouldBe(1);
    }

    [Fact]
    public async Task AddAsync_WhenCancelled_Throws()
    {
        var (provider, _, _) = Create();
        var cancelled = new CancellationToken(canceled: true);

        await Should.ThrowAsync<OperationCanceledException>(() => provider.AddAsync(new TestModel(1), cancelled));
    }

    [Fact]
    public async Task GetOneAsync_UnknownId_ReturnsNull()
    {
        var (provider, _, _) = Create();

        (await provider.GetOneAsync(404)).ShouldBeNull();
    }

    [Fact]
    public async Task GetOneAsync_WhenCancelled_Throws()
    {
        var (provider, _, _) = Create();
        var cancelled = new CancellationToken(canceled: true);

        await Should.ThrowAsync<OperationCanceledException>(() => provider.GetOneAsync(1, cancelled));
    }

    [Fact]
    public async Task UpdateAsync_ExistingItem_ReplacesItemAndNotifiesStateAndReceiver()
    {
        var (provider, state, receiver) = Create();
        await provider.AddAsync(new TestModel(4));
        var replacement = new TestModel(4);

        (await provider.UpdateAsync(replacement)).ShouldBeTrue();

        (await provider.GetOneAsync(4)).ShouldBeSameAs(replacement);
        state.UpdatedCalls.ShouldBe(1);
        await provider.FlushNotificationsAsync();
        receiver.UpdatedCalls.ShouldBe(1);
    }

    [Fact]
    public async Task UpdateAsync_UnknownItem_ReturnsFalseWithoutNotifying()
    {
        var (provider, state, receiver) = Create();

        (await provider.UpdateAsync(new TestModel(8))).ShouldBeFalse();

        state.UpdatedCalls.ShouldBe(0);
        await provider.FlushNotificationsAsync();
        receiver.UpdatedCalls.ShouldBe(0);
    }

    [Fact]
    public async Task UpdateAsync_NonIndexedItem_ThrowsNotImplemented()
    {
        var provider = new GenericMemoryDataProvider<int, PlainItem, EmptyDataReceiver<PlainItem>, DataStore<int, PlainItem>, StateProvider<PlainItem>>(
            CreateServices(out _),
            NullLogger<GenericMemoryDataProvider<int, PlainItem, EmptyDataReceiver<PlainItem>, DataStore<int, PlainItem>, StateProvider<PlainItem>>>.Instance);
        var item = new PlainItem { Name = "plain" };
        await provider.AddAsync(item);

        await Should.ThrowAsync<NotImplementedException>(() => provider.UpdateAsync(item));
    }

    [Fact]
    public async Task DeleteAsync_ExistingItem_RemovesItAndNotifiesStateAndReceiver()
    {
        var (provider, state, receiver) = Create();
        await provider.AddAsync(new TestModel(6));

        (await provider.DeleteAsync(6)).ShouldBeTrue();

        (await provider.GetOneAsync(6)).ShouldBeNull();
        state.DeletedCalls.ShouldBe(1);
        await provider.FlushNotificationsAsync();
        receiver.DeletedCalls.ShouldBe(1);
    }

    [Fact]
    public async Task DeleteAsync_UnknownItem_ReturnsFalseWithoutNotifying()
    {
        var (provider, state, receiver) = Create();

        (await provider.DeleteAsync(7)).ShouldBeFalse();

        state.DeletedCalls.ShouldBe(0);
        await provider.FlushNotificationsAsync();
        receiver.DeletedCalls.ShouldBe(0);
    }

    [Fact]
    public async Task DeleteAsync_WhenCancelled_Throws()
    {
        var (provider, _, _) = Create();
        var cancelled = new CancellationToken(canceled: true);

        await Should.ThrowAsync<OperationCanceledException>(() => provider.DeleteAsync(1, cancelled));
    }

    private static (GenericMemoryDataProvider<int, TestModel, TestReceiver, TestDataStore, TestStateProvider> Provider, TestStateProvider State, TestReceiver Receiver) Create()
    {
        var services = CreateServices(out var receiver);
        var state = services.GetRequiredService<TestStateProvider>();
        var provider = new GenericMemoryDataProvider<int, TestModel, TestReceiver, TestDataStore, TestStateProvider>(
            services,
            NullLogger<GenericMemoryDataProvider<int, TestModel, TestReceiver, TestDataStore, TestStateProvider>>.Instance);
        return (provider, state, receiver);
    }

    private static IServiceProvider CreateServices(out TestReceiver receiver)
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<TestDataStore>();
        services.AddSingleton(new TestStateProvider(NullLogger<ReadOnlyStateProvider<TestModel>>.Instance));
        receiver = new TestReceiver();
        services.AddSingleton(receiver);
        services.AddSingleton<DataStore<int, PlainItem>>();
        services.AddSingleton<StateProvider<PlainItem>>();
        return services.BuildServiceProvider();
    }
}

/// <summary>A data type that is not <see cref="IIndexedModel{TKey}"/>, so its ID cannot be read.</summary>
internal sealed class PlainItem
{
    public string Name { get; set; } = string.Empty;
}
