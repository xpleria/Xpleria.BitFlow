// -------------------------------------------------------------------------------
// <copyright file="HubTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1128, SA1402, SA1502, SA1518, SA1600, SA1602, SA1633, SA1649, CA2007, VSTHRD200, ASPDEPR004, ASPDEPR008
#nullable enable
namespace Xpleria.BitFlow.SignalR.Tests;

using System.Text.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xpleria.BitFlow.Providers;
using Xpleria.BitFlow.StateProviders;
using Xpleria.BitFlow.Stores;
using Xunit;

public sealed class HubTests
{
    [Fact]
    public async Task WireContract_InvocationsAndOrderedBroadcasts()
    {
        using var server = CreateServer();
        var provider = server.Services.GetRequiredService<TestProvider>();
        await provider.AddAsync(new Model { Id = 1, LastUpdated = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc), Name = "first" });
        await provider.FlushNotificationsAsync();
        var initial = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        var events = Channel.CreateUnbounded<(string, JsonElement)>();
        await using var first = Connect(server);
        await using var second = Connect(server);
        first.On<JsonElement>("InitialList", value => initial.TrySetResult(value));
        foreach (var name in new[] { "Added", "AddedRange", "Updated", "Deleted" })
        {
            second.On<JsonElement>(name, value => events.Writer.TryWrite((name, value)));
        }

        await first.StartAsync();
        var snapshot = await initial.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(1, snapshot.GetArrayLength());
        Assert.Equal("first", snapshot[0].GetProperty("name").GetString());
        Assert.True(snapshot[0].TryGetProperty("lastUpdated", out _));
        Assert.False(snapshot[0].TryGetProperty("LastUpdated", out _));
        await second.StartAsync();
        Assert.Single(await first.InvokeAsync<Model[]>("GetAll"));
        Assert.Single(await first.InvokeAsync<Model[]>("GetMultiple", null, 0));
        Assert.Empty(await first.InvokeAsync<Model[]>("GetMultiple", new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc), 1));
        Assert.Equal(2, await first.InvokeAsync<int>("Add", new Model { Id = 2, Name = "two" }));
        Assert.Equal(2, await first.InvokeAsync<int>("AddRange", new[] { new Model { Id = 3 }, new Model { Id = 4 } }));
        var afterTimestamp = await first.InvokeAsync<Model[]>("GetMultiple", new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc), 1);
        Assert.Single(afterTimestamp);
        Assert.True(afterTimestamp[0].LastUpdated > new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        Assert.True(await first.InvokeAsync<bool>("Update", new Model { Id = 2, Name = "changed" }));
        Assert.True(await first.InvokeAsync<bool>("Delete", 2));
        await provider.AddAsync(new Model { Id = 5, LastUpdated = new DateTime(2021, 1, 1, 0, 0, 0, DateTimeKind.Utc) });
        await provider.AddRangeAsync(new[] { new Model { Id = 6 }, new Model { Id = 7 } });
        Assert.True(await provider.UpdateAsync(new Model { Id = 5, Name = "server" }));
        Assert.True(await provider.DeleteAsync(5));
        var sorted = await first.InvokeAsync<Model[]>("GetMultiple", null, 2);
        Assert.Equal(2, sorted.Length);
        Assert.True(sorted[0].LastUpdated <= sorted[1].LastUpdated);
        await provider.FlushNotificationsAsync();
        var received = new List<(string, JsonElement)>();
        for (var i = 0; i < 8; i++)
        {
            received.Add(await events.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10)));
        }

        Assert.Equal(new[] { "Added", "AddedRange", "Updated", "Deleted", "Added", "AddedRange", "Updated", "Deleted" }, received.Select(x => x.Item1));
        Assert.Equal(2, received[0].Item2.GetProperty("id").GetInt32());
        Assert.Equal(2, received[1].Item2.GetArrayLength());
        Assert.Equal("changed", received[3].Item2.GetProperty("name").GetString());
        var error = await Assert.ThrowsAsync<HubException>(() => first.InvokeAsync<int>("Add", new Model { Id = 99 }));
        Assert.DoesNotContain("secret", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task InitialList_IsSentInStepWithQueuedBroadcasts()
    {
        using var server = CreateServer();
        var provider = server.Services.GetRequiredService<TestProvider>();
        var state = server.Services.GetRequiredService<StateProvider<Model>>();
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var log = Channel.CreateUnbounded<string>();
        await using var client = Connect(server);
        client.On<JsonElement>("InitialList", value => log.Writer.TryWrite("InitialList:" + string.Join(",", value.EnumerateArray().Select(x => x.GetProperty("id").GetInt32()))));
        client.On<JsonElement>("Added", value => log.Writer.TryWrite("Added:" + value.GetProperty("id").GetInt32()));

        // Hold the notification queue, then write: the broadcast for 1 is queued but not sent.
#pragma warning disable VSTHRD003 // The test owns release.
        state.EnqueueNotification(_ => release.Task);
#pragma warning restore VSTHRD003
        await provider.AddAsync(new Model { Id = 1 });
        var connecting = client.StartAsync();

        // Once the server has registered the connection, the snapshot (which contains 1) is queued
        // behind 1's broadcast, so nothing reaches the client until the queue is released.
        await server.Services.GetRequiredService<ConnectedSignal>().Connected.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await Task.Delay(200);
        Assert.False(log.Reader.TryRead(out var early), early);
        release.SetResult(true);
        await connecting.WaitAsync(TimeSpan.FromSeconds(10));
        await provider.AddAsync(new Model { Id = 2 });

        var received = new List<string>();
        for (var i = 0; i < 3; i++)
        {
            received.Add(await log.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10)));
        }

        Assert.Equal(new[] { "Added:1", "InitialList:1", "Added:2" }, received);
    }

    [Fact]
    public async Task ReadOnlyHub_RejectsUpdateAndDelete()
    {
        using var server = CreateServer();
        await using var connection = Connect(server, "/readonly");
        await connection.StartAsync();
        await Assert.ThrowsAsync<HubException>(() => connection.InvokeAsync<bool>("Update", new Model { Id = 1 }));
        await Assert.ThrowsAsync<HubException>(() => connection.InvokeAsync<bool>("Delete", 1));
    }

    private static TestServer CreateServer() => new(new WebHostBuilder()
        .ConfigureServices(services =>
        {
            services.AddBitFlowHub<TestHub, Model>();
            services.AddSingleton<ConnectedSignal>();
            services.AddSingleton<DataStore<int, Model>>();
            services.AddSingleton<StateProvider<Model>>();
            services.AddSingleton<TestProvider>();
            services.AddSingleton<IDataProvider<int, Model>>(sp => sp.GetRequiredService<TestProvider>());
            services.AddSingleton<IReadOnlyDataProvider<int, Model>>(sp => sp.GetRequiredService<TestProvider>());
        })
        .Configure(app =>
        {
            app.UseRouting();
            app.UseEndpoints(endpoints =>
            {
                endpoints.MapBitFlowHub<TestHub>("/hub");
                endpoints.MapBitFlowHub<ReadOnlyDataHub<int, Model>>("/readonly");
            });
        }));

    private static HubConnection Connect(TestServer server, string path = "/hub") => new HubConnectionBuilder()
        .WithUrl("http://localhost" + path, options =>
        {
            options.Transports = HttpTransportType.LongPolling;
            options.HttpMessageHandlerFactory = _ => server.CreateHandler();
        })
        .Build();
}

public sealed class Model : DataModel<int>
{
    public Model() : base(0) { }

    public string Name { get; set; } = string.Empty;
}

public sealed class TestHub : DataHub<int, Model>
{
    private readonly ConnectedSignal signal;

    public TestHub(IDataProvider<int, Model> provider, ILogger<ReadOnlyDataHub<int, Model>> logger, ConnectedSignal signal)
        : base(provider, logger) => this.signal = signal;

    public override Task OnConnectedAsync()
    {
        // SignalR registers the connection (Clients.All) before it calls the hub's OnConnectedAsync.
        this.signal.Connected.TrySetResult(true);
        return base.OnConnectedAsync();
    }
}

public sealed class ConnectedSignal
{
    public TaskCompletionSource<bool> Connected { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}

public sealed class TestProvider : MemoryDataProvider<int, Model, HubBroadcastReceiver<TestHub, Model>, DataStore<int, Model>, StateProvider<Model>>
{
    public TestProvider(IServiceProvider services, ILogger<MemoryDataProvider<int, Model, HubBroadcastReceiver<TestHub, Model>, DataStore<int, Model>, StateProvider<Model>>> logger) : base(services, logger) { }

    public override Task<int> AddAsync(Model dataObject, CancellationToken cancellationToken = default) =>
        dataObject.Id == 99 ? throw new InvalidOperationException("secret provider detail") : base.AddAsync(dataObject, cancellationToken);
}
