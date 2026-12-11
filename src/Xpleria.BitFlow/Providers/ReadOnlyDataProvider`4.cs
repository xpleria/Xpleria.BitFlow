// -------------------------------------------------------------------------------
// <copyright file="ReadOnlyDataProvider`4.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xpleria.BitFlow.Receivers;
using Xpleria.BitFlow.SourceGeneration;
using Xpleria.BitFlow.StateProviders;

/// <summary>
/// The base class for a provider of a read-only type of data.
/// </summary>
/// <typeparam name="TKey">The type of key to be used for the data provider.</typeparam>
/// <typeparam name="TDataType">The type of data that the provider manages.</typeparam>
/// <typeparam name="TReceiver">The type of the receiver for the data type.</typeparam>
/// <typeparam name="TStateProvider">The type of the state provider that manages the state for the data type.</typeparam>
/// <remarks>
/// Receivers are notified by ordered background delivery: a write queues its receiver callbacks
/// on the state provider's notification queue (<see cref="NotifyReceivers"/>) and returns without
/// waiting for them. Receivers see every write once, in write order, outside the gate. A receiver
/// that throws is logged and does not affect the write or the other receivers. Call
/// <see cref="FlushNotificationsAsync"/> to wait for delivery.
/// </remarks>
[GenerateGenericArity(
    receiver: "global::Xpleria.BitFlow.Receivers.IReadOnlyDataReceiver<TDataType>",
    stateProvider: "global::Xpleria.BitFlow.StateProviders.IReadOnlyStateProvider<TDataType>")]
public abstract class ReadOnlyDataProvider<TKey, TDataType, TReceiver, TStateProvider> : IReadOnlyDataProvider<TKey, TDataType>, IOrderedSnapshotSource<TDataType>, IDisposable, IAsyncDisposable
    where TReceiver : IReadOnlyDataReceiver<TDataType>
    where TStateProvider : IReadOnlyStateProvider<TDataType>
{
    private bool hasQueuedNotifications;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReadOnlyDataProvider{TKey, TDataType, TReceiver, TStateProvider}"/> class.
    /// </summary>
    /// <param name="serviceProvider">The dependency injection service provider.</param>
    /// <param name="logger">The logging service.</param>
    /// <remarks>
    /// <see cref="InitializeStateVariables"/> is <em>not</em> invoked here: the state provider gate is
    /// async and a constructor cannot await it. Derived types that need initialization call
    /// <see cref="InitializeStateVariablesAsync"/> from their own async setup path.
    /// </remarks>
    protected ReadOnlyDataProvider(IServiceProvider serviceProvider, ILogger<ReadOnlyDataProvider<TKey, TDataType, TReceiver, TStateProvider>> logger)
    {
        this.ServiceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        this.Logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.StateProvider = this.ServiceProvider.GetRequiredService<TStateProvider>();

        // TODO: Add try catch
        this.Receivers = this.ServiceProvider.GetServices<TReceiver>().ToList();
    }

    /// <summary>
    /// Gets or sets how long <see cref="DisposeAsync"/> waits for this provider's queued receiver
    /// notifications before it stops waiting (they are still delivered in the background).
    /// </summary>
    public TimeSpan NotificationDrainTimeout { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Gets the dependency injection service provider.
    /// </summary>
    protected IServiceProvider ServiceProvider { get; }

    /// <summary>
    /// Gets the logging service.
    /// </summary>
    protected ILogger Logger { get; }

    /// <summary>
    /// Gets the receiver.
    /// </summary>
    protected IReadOnlyList<TReceiver> Receivers { get; }

    /// <summary>
    /// Gets the state provicer.
    /// </summary>
    protected TStateProvider StateProvider { get; }

    /// <summary>
    /// Waits until every receiver notification queued before this call has been delivered.
    /// </summary>
    /// <param name="cancellationToken">Cancels the wait, not the delivery.</param>
    /// <returns>A task that completes when the earlier notifications are delivered.</returns>
    public Task FlushNotificationsAsync(CancellationToken cancellationToken = default) =>
        this.StateProvider.FlushNotificationsAsync(cancellationToken);

    /// <inheritdoc/>
    public async Task DeliverSnapshotInOrderAsync(Func<IReadOnlyList<TDataType>, CancellationToken, Task> deliver, CancellationToken cancellationToken = default)
    {
        if (deliver is null)
        {
            throw new ArgumentNullException(nameof(deliver));
        }

        var delivered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await this.StateProvider.ExecuteThreadSafeAsync(
            async () =>
            {
                var snapshot = new List<TDataType>();
                await foreach (var item in this.GetAllAsync(cancellationToken).ConfigureAwait(false))
                {
                    snapshot.Add(item);
                }

                this.StateProvider.EnqueueNotification(async ct =>
                {
                    try
                    {
                        await deliver(snapshot, ct).ConfigureAwait(false);
                        delivered.TrySetResult(true);
                    }
                    catch (Exception e)
                    {
                        delivered.TrySetException(e);
                    }
                });
            },
            cancellationToken).ConfigureAwait(false);

        using (cancellationToken.Register(static state => ((TaskCompletionSource<bool>)state!).TrySetCanceled(), delivered))
        {
            await delivered.Task.ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Releases resources without waiting: queued notifications are still delivered in the
    /// background. Prefer <see cref="DisposeAsync"/>, which waits for them.
    /// </summary>
    public void Dispose()
    {
        this.Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Waits (up to <see cref="NotificationDrainTimeout"/>) for the receiver notifications this
    /// instance queued, so receivers resolved from a scope are not used after the scope ends.
    /// </summary>
    /// <returns>A task that completes when disposal is done.</returns>
    public async ValueTask DisposeAsync()
    {
        await this.DisposeAsyncCore().ConfigureAwait(false);
        this.Dispose(false);
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc/>
    public abstract Task<TKey> AddAsync(TDataType dataObject, CancellationToken cancellationToken = default);

    /// <inheritdoc/>
    public abstract Task<int> AddRangeAsync(IEnumerable<TDataType> dataObjects, CancellationToken cancellationToken = default);

    /// <inheritdoc/>
    public abstract IAsyncEnumerable<TDataType> ExecuteQueryAsync(DataQueryOptions<TDataType>? options = null, CancellationToken cancellationToken = default);

    /// <inheritdoc/>
    public abstract IAsyncEnumerable<TDataType> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Queues one receiver callback per receiver for ordered background delivery. Call it from
    /// inside the gate, after the write, so the queue order is the write order.
    /// </summary>
    /// <param name="notify">The callback, for example
    /// <c>(receiver, ct) =&gt; receiver.AddedAsync(item, ct)</c>.</param>
    protected void NotifyReceivers(Func<TReceiver, CancellationToken, Task> notify)
    {
        if (notify is null)
        {
            throw new ArgumentNullException(nameof(notify));
        }

        if (this.Receivers.Count == 0)
        {
            return;
        }

        var receivers = this.Receivers;
        var logger = this.Logger;
        this.hasQueuedNotifications = true;
        this.StateProvider.EnqueueNotification(async cancellationToken =>
        {
            foreach (var receiver in receivers)
            {
                try
                {
                    await notify(receiver, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception e)
                {
                    logger.LogError(e, "Receiver {receiver} failed while handling a notification. {message}", receiver?.GetType().FullName, e.Message);
                }
            }
        });
    }

    /// <summary>
    /// Releases resources.
    /// </summary>
    /// <param name="disposing">Whether this is called from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
    }

    /// <summary>
    /// Waits, bounded by <see cref="NotificationDrainTimeout"/>, for queued notifications.
    /// </summary>
    /// <returns>A task that completes when the wait is over.</returns>
    protected virtual async ValueTask DisposeAsyncCore()
    {
        if (!this.hasQueuedNotifications)
        {
            return;
        }

        using var timeout = new CancellationTokenSource(this.NotificationDrainTimeout);
        try
        {
            await this.StateProvider.FlushNotificationsAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            this.Logger.LogWarning("Receiver notifications were not delivered within {timeout}; disposal stops waiting.", this.NotificationDrainTimeout);
        }
        catch (ObjectDisposedException)
        {
        }
    }

    /// <summary>
    /// This method is called inside the state provider gate and is called only once.
    /// Override this method to initialize state provider properties.
    /// </summary>
    protected virtual void InitializeStateVariables()
    {
    }

    /// <summary>
    /// Runs <see cref="InitializeStateVariables"/> once, inside the state provider gate.
    /// Call this from an async setup path (constructor bodies cannot await).
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when initialization is done.</returns>
    protected virtual async Task InitializeStateVariablesAsync(CancellationToken cancellationToken = default)
    {
        if (this.StateProvider.StateVariablesInitialized)
        {
            return;
        }

        await this.StateProvider.InitAsync(
            () =>
            {
                this.InitializeStateVariables();
                return Task.CompletedTask;
            },
            cancellationToken).ConfigureAwait(false);
    }
}
