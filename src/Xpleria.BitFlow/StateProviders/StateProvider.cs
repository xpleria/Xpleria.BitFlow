// -------------------------------------------------------------------------------
// <copyright file="StateProvider.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.StateProviders;

using System;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

/// <summary>
/// The base class for a state provider.
/// </summary>
/// <remarks>
/// Besides the gate, a state provider owns the ordered notification queue
/// (<see cref="EnqueueNotification"/>). It is shared by every data provider that uses this
/// state provider, so it should be registered as a singleton: that is what makes the gate and
/// the delivery order global for the data type.
/// </remarks>
public abstract class StateProvider : IStateProvider, IDisposable, IAsyncDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly AsyncLocal<bool> gateHeld = new();
    private readonly AsyncLocal<bool> onNotificationWorker = new();
    private readonly Channel<Func<CancellationToken, Task>> notifications =
        Channel.CreateUnbounded<Func<CancellationToken, Task>>(new UnboundedChannelOptions { SingleReader = true });

    private readonly CancellationTokenSource notificationAbort = new();
    private readonly object workerStartLock = new();
    private Task? notificationWorker;
    private bool disposed;

    /// <inheritdoc/>
    public bool StateVariablesInitialized { get; private set; }

    /// <summary>
    /// Gets or sets how long <see cref="DisposeAsync"/> waits for queued notifications to be
    /// delivered before it cancels them.
    /// </summary>
    public TimeSpan NotificationDrainTimeout { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Stops accepting notifications. Already-queued notifications are still delivered in the
    /// background; use <see cref="DisposeAsync"/> to wait for them.
    /// </summary>
    public void Dispose()
    {
        this.Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Stops accepting notifications and waits up to <see cref="NotificationDrainTimeout"/> for
    /// the queued ones to be delivered, then cancels the rest.
    /// </summary>
    /// <returns>A task that completes when disposal is done.</returns>
    public async ValueTask DisposeAsync()
    {
        await this.DisposeAsyncCore().ConfigureAwait(false);
        this.Dispose(false);
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc/>
    public void EnqueueNotification(Func<CancellationToken, Task> notification)
    {
        if (notification is null)
        {
            throw new ArgumentNullException(nameof(notification));
        }

        if (!this.notifications.Writer.TryWrite(notification))
        {
            throw new ObjectDisposedException(this.GetType().Name, "The state provider no longer accepts notifications.");
        }

        this.EnsureNotificationWorker();
    }

    /// <inheritdoc/>
    public async Task FlushNotificationsAsync(CancellationToken cancellationToken = default)
    {
        // A receiver flushing from the worker would wait for itself.
        if (this.onNotificationWorker.Value || this.notificationWorker is null)
        {
            return;
        }

        var delivered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!this.notifications.Writer.TryWrite(_ =>
        {
            delivered.TrySetResult(true);
            return Task.CompletedTask;
        }))
        {
            // Completed queue: everything already queued drains on its own; wait for the worker.
            await this.WaitForWorkerAsync(cancellationToken).ConfigureAwait(false);
            return;
        }

        using (cancellationToken.Register(static state => ((TaskCompletionSource<bool>)state!).TrySetCanceled(), delivered))
        {
            // If disposal aborts the worker before it reaches the marker, the worker's end
            // completes the wait instead.
#pragma warning disable VSTHRD003 // The worker is this instance's own task; see DisposeAsyncCore.
            await (await Task.WhenAny(delivered.Task, this.notificationWorker).ConfigureAwait(false)).ConfigureAwait(false);
#pragma warning restore VSTHRD003
            cancellationToken.ThrowIfCancellationRequested();
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// <see cref="SemaphoreSlim"/> is not reentrant, whereas the <c>lock</c> (<see cref="Monitor"/>)
    /// it replaced was. A call made from within the gate on the same logical flow — for example a
    /// state-provider override that calls back into a gated provider method — is allowed to proceed
    /// without re-acquiring the gate so that it cannot deadlock.
    /// </remarks>
    public async Task ExecuteThreadSafeAsync(Func<Task> action, CancellationToken cancellationToken = default)
    {
        if (this.gateHeld.Value)
        {
            if (action is not null)
            {
                await action().ConfigureAwait(false);
            }

            return;
        }

        await this.gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            this.gateHeld.Value = true;
            if (action is not null)
            {
                await action().ConfigureAwait(false);
            }
        }
        finally
        {
            this.gateHeld.Value = false;
            this.gate.Release();
        }
    }

    /// <inheritdoc/>
    public async Task<TReturn> ExecuteThreadSafeAsync<TReturn>(Func<Task<TReturn>> func, CancellationToken cancellationToken = default)
    {
        if (this.gateHeld.Value)
        {
            return func is null ? default! : await func().ConfigureAwait(false);
        }

        await this.gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            this.gateHeld.Value = true;
            return func is null ? default! : await func().ConfigureAwait(false);
        }
        finally
        {
            this.gateHeld.Value = false;
            this.gate.Release();
        }
    }

    /// <inheritdoc/>
    public Task InitAsync(Func<Task> action, CancellationToken cancellationToken = default) => this.ExecuteThreadSafeAsync(
        async () =>
        {
            this.StateVariablesInitialized = true;
            if (action is not null)
            {
                await action().ConfigureAwait(false);
            }

            this.OnInit();
        },
        cancellationToken);

    /// <summary>
    /// A method called when the state provider is being initialized.
    /// </summary>
    protected virtual void OnInit()
    {
    }

    /// <summary>
    /// Called when a queued notification throws. Data providers catch receiver exceptions
    /// themselves, so this only sees failures of notifications queued by other code.
    /// </summary>
    /// <param name="exception">The exception.</param>
    protected virtual void OnNotificationFailed(Exception exception)
    {
    }

    /// <summary>
    /// Releases resources.
    /// </summary>
    /// <param name="disposing">Whether this is called from <see cref="Dispose()"/> or
    /// <see cref="DisposeAsync"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (this.disposed)
        {
            return;
        }

        this.disposed = true;
        this.notifications.Writer.TryComplete();

        // The gate is not disposed: a write that is still in flight (or queued behind the gate)
        // would otherwise fail with ObjectDisposedException instead of completing.
    }

    /// <summary>
    /// Completes the notification queue and waits for it to drain (bounded by
    /// <see cref="NotificationDrainTimeout"/>), then cancels whatever is left.
    /// </summary>
    /// <returns>A task that completes when the worker has stopped or was abandoned.</returns>
    protected virtual async ValueTask DisposeAsyncCore()
    {
        this.notifications.Writer.TryComplete();
        var worker = this.notificationWorker;
        if (worker is null)
        {
            return;
        }

        // VSTHRD003: the worker is the task this instance started; every await here uses
        // ConfigureAwait(false), so no synchronization-context deadlock is possible.
#pragma warning disable VSTHRD003
        using (var drainTimeout = new CancellationTokenSource())
        {
            if (await Task.WhenAny(worker, Task.Delay(this.NotificationDrainTimeout, drainTimeout.Token)).ConfigureAwait(false) == worker)
            {
                await CancelAsync(drainTimeout).ConfigureAwait(false);
                return;
            }
        }

        await CancelAsync(this.notificationAbort).ConfigureAwait(false);
        using (var abortTimeout = new CancellationTokenSource())
        {
            if (await Task.WhenAny(worker, Task.Delay(this.NotificationDrainTimeout, abortTimeout.Token)).ConfigureAwait(false) == worker)
            {
                await CancelAsync(abortTimeout).ConfigureAwait(false);
            }
        }
#pragma warning restore VSTHRD003
    }

    private static Task CancelAsync(CancellationTokenSource source)
    {
#if NET8_0_OR_GREATER
        return source.CancelAsync();
#else
        source.Cancel();
        return Task.CompletedTask;
#endif
    }

    private void EnsureNotificationWorker()
    {
        if (this.notificationWorker is not null)
        {
            return;
        }

        lock (this.workerStartLock)
        {
            if (this.notificationWorker is not null)
            {
                return;
            }

            // Notifications are usually queued from inside the gate. Without suppressing the
            // execution-context flow the worker would inherit gateHeld == true, and a receiver
            // calling back into a gated method would skip the gate.
            using (ExecutionContext.SuppressFlow())
            {
                this.notificationWorker = Task.Run(this.DeliverNotificationsAsync);
            }
        }
    }

    private async Task WaitForWorkerAsync(CancellationToken cancellationToken)
    {
        var worker = this.notificationWorker;
        if (worker is null)
        {
            return;
        }

        var cancelled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using (cancellationToken.Register(static state => ((TaskCompletionSource<bool>)state!).TrySetCanceled(), cancelled))
        {
#pragma warning disable VSTHRD003 // The worker is this instance's own task; see DisposeAsyncCore.
            await (await Task.WhenAny(worker, cancelled.Task).ConfigureAwait(false)).ConfigureAwait(false);
#pragma warning restore VSTHRD003
        }
    }

    private async Task DeliverNotificationsAsync()
    {
        this.onNotificationWorker.Value = true;
        var reader = this.notifications.Reader;
        try
        {
            while (await reader.WaitToReadAsync(this.notificationAbort.Token).ConfigureAwait(false))
            {
                while (reader.TryRead(out var notification))
                {
                    try
                    {
                        await notification(this.notificationAbort.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (this.notificationAbort.IsCancellationRequested)
                    {
                        return;
                    }
                    catch (Exception e)
                    {
                        this.OnNotificationFailed(e);
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Disposal gave up waiting; the remaining notifications are dropped.
        }
    }
}
