// -------------------------------------------------------------------------------
// <copyright file="OrderedReceiverDeliveryTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649, VSTHRD003
#nullable enable

namespace Xpleria.BitFlow.UnitTests;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using Xpleria.BitFlow.Providers;
using Xpleria.BitFlow.Receivers;
using Xpleria.BitFlow.StateProviders;
using Xunit;

/// <summary>
/// Ordered background delivery of receiver notifications (owner decision 2026-12-11, "2. B").
/// </summary>
public sealed class OrderedReceiverDeliveryTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task ConcurrentWrites_AreDeliveredInWriteOrder()
    {
        var (provider, state, receivers) = Create(1);
        var log = receivers[0];

        await Task.WhenAll(Enumerable.Range(1, 200).Select(i => Task.Run(() => provider.AddAsync(new TestModel(i)))));
        foreach (var i in Enumerable.Range(1, 200).Where(i => i % 3 == 0))
        {
            await provider.UpdateAsync(new TestModel(i));
        }

        foreach (var i in Enumerable.Range(1, 200).Where(i => i % 5 == 0))
        {
            await provider.DeleteAsync(i);
        }

        await provider.FlushNotificationsAsync().WaitAsync(Timeout);

        // The state provider is notified inside the gate, so its log is the write order.
        log.Events.ShouldBe(state.Events);
        log.Events.Count.ShouldBe(200 + 66 + 40);
    }

    [Fact]
    public async Task SlowReceiver_DoesNotBlockWriters()
    {
        var (provider, _, receivers) = Create(1);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        receivers[0].OnAdded = _ => release.Task;

        await provider.AddAsync(new TestModel(1)).WaitAsync(Timeout);
        await provider.AddAsync(new TestModel(2)).WaitAsync(Timeout);
        (await provider.GetOneAsync(2).WaitAsync(Timeout)).ShouldNotBeNull();

        receivers[0].Events.ShouldBeEmpty();
        release.SetResult(true);
        await provider.FlushNotificationsAsync().WaitAsync(Timeout);
        receivers[0].Events.ShouldBe(["added:1", "added:2"]);
    }

    [Fact]
    public async Task ThrowingReceiver_DoesNotFailTheWriteOrSkipOtherReceivers()
    {
        var (provider, _, receivers) = Create(2);
        receivers[0].OnAdded = _ => throw new InvalidOperationException("receiver failure");

        (await provider.AddAsync(new TestModel(7))).ShouldBe(7);
        await provider.AddAsync(new TestModel(8));
        await provider.FlushNotificationsAsync().WaitAsync(Timeout);

        receivers[1].Events.ShouldBe(["added:7", "added:8"]);
    }

    [Fact]
    public async Task ReceiverCallingBackIntoTheProvider_DoesNotDeadlock()
    {
        var (provider, _, receivers) = Create(1);
        receivers[0].OnAdded = async model =>
        {
            if (model.Id < 100)
            {
                (await provider.GetOneAsync(model.Id)).ShouldNotBeNull();
                await provider.AddAsync(new TestModel(model.Id + 100));
            }
        };

        await provider.AddAsync(new TestModel(1)).WaitAsync(Timeout);
        await provider.FlushNotificationsAsync().WaitAsync(Timeout);
        await provider.FlushNotificationsAsync().WaitAsync(Timeout);

        receivers[0].Events.ShouldBe(["added:1", "added:101"]);
        (await provider.GetOneAsync(101)).ShouldNotBeNull();
    }

    [Fact]
    public async Task ReceiverCallback_DoesNotInheritTheWritersGate()
    {
        // The worker is started from inside the gate; if it inherited the gate's AsyncLocal flag a
        // receiver's write would bypass the gate and run concurrently with the next writer.
        var (provider, state, receivers) = Create(1);
        var inGate = 0;
        var overlapped = false;
        state.OnAdded = async () =>
        {
            if (Interlocked.Increment(ref inGate) > 1)
            {
                overlapped = true;
            }

            await Task.Delay(1);
            Interlocked.Decrement(ref inGate);
        };
        receivers[0].OnAdded = model => model.Id < 1000 ? provider.AddAsync(new TestModel(model.Id + 1000)) : Task.CompletedTask;

        await Task.WhenAll(Enumerable.Range(1, 50).Select(i => Task.Run(() => provider.AddAsync(new TestModel(i)))));
        for (var i = 0; i < 3; i++)
        {
            await provider.FlushNotificationsAsync().WaitAsync(Timeout);
        }

        overlapped.ShouldBeFalse();
        (await ToListAsync(provider.GetAllAsync())).Count.ShouldBe(100);
    }

    [Fact]
    public async Task Flush_WithNothingQueued_CompletesImmediately()
    {
        var (provider, _, _) = Create(0);

        await provider.AddAsync(new TestModel(1));

        provider.FlushNotificationsAsync().IsCompleted.ShouldBeTrue();
    }

    [Fact]
    public async Task Flush_FromInsideAReceiver_DoesNotWaitForItself()
    {
        var (provider, _, receivers) = Create(1);
        receivers[0].OnAdded = _ => provider.FlushNotificationsAsync();

        await provider.AddAsync(new TestModel(1));

        await provider.FlushNotificationsAsync().WaitAsync(Timeout);
        receivers[0].Events.ShouldBe(["added:1"]);
    }

    [Fact]
    public async Task Flush_HonoursItsCancellationToken()
    {
        var (provider, _, receivers) = Create(1);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        receivers[0].OnAdded = _ => release.Task;
        await provider.AddAsync(new TestModel(1));
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Should.ThrowAsync<OperationCanceledException>(() => provider.FlushNotificationsAsync(cts.Token));

        release.SetResult(true);
        await provider.FlushNotificationsAsync().WaitAsync(Timeout);
    }

    [Fact]
    public async Task StateProviderDisposeAsync_DeliversWhatWasQueued()
    {
        var (provider, state, receivers) = Create(1);
        receivers[0].OnAdded = async _ => await Task.Delay(20);
        for (var i = 1; i <= 5; i++)
        {
            await provider.AddAsync(new TestModel(i));
        }

        await state.DisposeAsync().AsTask().WaitAsync(Timeout);

        receivers[0].Events.Count.ShouldBe(5);
        Should.Throw<ObjectDisposedException>(() => state.EnqueueNotification(_ => Task.CompletedTask));
    }

    [Fact]
    public async Task StateProviderDisposeAsync_GivesUpOnAHungReceiver()
    {
        var (provider, state, receivers) = Create(1);
        receivers[0].OnAdded = _ => Task.Delay(Timeout.Add(Timeout));
        state.NotificationDrainTimeout = TimeSpan.FromMilliseconds(100);
        await provider.AddAsync(new TestModel(1));

        await state.DisposeAsync().AsTask().WaitAsync(Timeout);
    }

    [Fact]
    public async Task ProviderDisposeAsync_WaitsForItsNotifications()
    {
        var (provider, _, receivers) = Create(1);
        receivers[0].OnAdded = async _ => await Task.Delay(50);
        await provider.AddAsync(new TestModel(1));
        await provider.AddAsync(new TestModel(2));

        await provider.DisposeAsync().AsTask().WaitAsync(Timeout);

        receivers[0].Events.ShouldBe(["added:1", "added:2"]);
    }

    [Fact]
    public async Task ProviderDisposeAsync_StopsWaitingAfterItsTimeout()
    {
        var (provider, _, receivers) = Create(1);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        receivers[0].OnAdded = _ => release.Task;
        provider.NotificationDrainTimeout = TimeSpan.FromMilliseconds(100);
        await provider.AddAsync(new TestModel(1));

        await provider.DisposeAsync().AsTask().WaitAsync(Timeout);

        receivers[0].Events.ShouldBeEmpty();
        release.SetResult(true);
    }

    [Fact]
    public void EnqueueNotification_Null_Throws()
    {
        var (_, state, _) = Create(0);

        Should.Throw<ArgumentNullException>(() => state.EnqueueNotification(null!));
    }

    private static async Task<List<T>> ToListAsync<T>(IAsyncEnumerable<T> items)
    {
        var list = new List<T>();
        await foreach (var item in items)
        {
            list.Add(item);
        }

        return list;
    }

    private static (MemoryDataProvider<int, TestModel, ScriptedReceiver, TestDataStore, RecordingStateProvider> Provider, RecordingStateProvider State, ScriptedReceiver[] Receivers) Create(int receiverCount)
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<TestDataStore>();
        var state = new RecordingStateProvider();
        services.AddSingleton(state);
        var receivers = Enumerable.Range(0, receiverCount).Select(_ => new ScriptedReceiver()).ToArray();
        foreach (var receiver in receivers)
        {
            services.AddSingleton(receiver);
        }

        var serviceProvider = services.BuildServiceProvider();
        var provider = new MemoryDataProvider<int, TestModel, ScriptedReceiver, TestDataStore, RecordingStateProvider>(
            serviceProvider,
            NullLogger<MemoryDataProvider<int, TestModel, ScriptedReceiver, TestDataStore, RecordingStateProvider>>.Instance);
        return (provider, state, receivers);
    }
}

internal sealed class ScriptedReceiver : EmptyDataReceiver<TestModel>
{
    private readonly ConcurrentQueue<string> events = new();

    public Func<TestModel, Task>? OnAdded { get; set; }

    public List<string> Events => this.events.ToList();

    public override async Task AddedAsync(TestModel dataObject, CancellationToken cancellationToken = default)
    {
        if (this.OnAdded is not null)
        {
            await this.OnAdded(dataObject);
        }

        this.events.Enqueue($"added:{dataObject.Id}");
    }

    public override Task UpdatedAsync(TestModel dataObject, CancellationToken cancellationToken = default)
    {
        this.events.Enqueue($"updated:{dataObject.Id}");
        return Task.CompletedTask;
    }

    public override Task DeletedAsync(TestModel dataObject, CancellationToken cancellationToken = default)
    {
        this.events.Enqueue($"deleted:{dataObject.Id}");
        return Task.CompletedTask;
    }
}

internal sealed class RecordingStateProvider : StateProvider<TestModel>
{
    private readonly ConcurrentQueue<string> events = new();

    public RecordingStateProvider()
        : base(NullLogger<ReadOnlyStateProvider<TestModel>>.Instance)
    {
    }

    public Func<Task>? OnAdded { get; set; }

    public List<string> Events => this.events.ToList();

    public override async Task AddedAsync(TestModel dataObject, CancellationToken cancellationToken = default)
    {
        if (this.OnAdded is not null)
        {
            await this.OnAdded();
        }

        this.events.Enqueue($"added:{dataObject.Id}");
    }

    public override Task UpdatedAsync(TestModel dataObject, CancellationToken cancellationToken = default)
    {
        this.events.Enqueue($"updated:{dataObject.Id}");
        return Task.CompletedTask;
    }

    public override Task DeletedAsync(TestModel dataObject, CancellationToken cancellationToken = default)
    {
        this.events.Enqueue($"deleted:{dataObject.Id}");
        return Task.CompletedTask;
    }
}
