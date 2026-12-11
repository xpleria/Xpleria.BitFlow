// -------------------------------------------------------------------------------
// <copyright file="AddQueueProcessor`4.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xpleria.BitFlow.StateProviders;

/// <summary>
/// The base class for a provider of a read-only type of data.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
/// <typeparam name="TDataType">The type of data that the provider manages.</typeparam>
/// <typeparam name="TProvider">The type of the provider for the data type.</typeparam>
/// <typeparam name="TStateProvider">The type of the state provider that manages the state for the data type.</typeparam>
/// <remarks>
/// Items are buffered in a <see cref="Channel{T}"/> and drained by a single long-running consumer task.
/// Batching is size-driven: the consumer drains whatever is currently available, so ordering is
/// preserved end-to-end and a well-behaved provider drains in-flight batches on shutdown. Shutdown is
/// bounded by <see cref="DrainTimeout"/>, after which the consumer is aborted.
/// </remarks>
public class AddQueueProcessor<TKey, TDataType, TProvider, TStateProvider> : IAddQueueProcessor<TDataType>, IAsyncDisposable
    where TProvider : IReadOnlyDataProvider<TKey, TDataType>
    where TStateProvider : IReadOnlyStateProvider<TDataType>
{
    private readonly CancellationTokenSource cancellationTokenSource = new();
    private readonly Channel<TDataType> addQueue = Channel.CreateUnbounded<TDataType>();
    private Task? queueProcessorTask;
    private CancellationTokenRegistration cancellationRegistration;
    private bool isCompleted;

    /// <summary>
    /// Initializes a new instance of the <see cref="AddQueueProcessor{TKey, TDataType, TReceiver, TStateProvider}"/> class.
    /// </summary>
    /// <param name="scopeFactory">The dependency injection scope factory.</param>
    /// <param name="logger">The logging service.</param>
    public AddQueueProcessor(IServiceScopeFactory scopeFactory, ILogger<AddQueueProcessor<TKey, TDataType, TProvider, TStateProvider>> logger)
    {
        this.ScopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        this.Logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // TStateProvider is resolved once at construction time: it is assumed to be a long-lived
        // (singleton-shaped) collaborator shared across every flush, unlike TProvider below, which is
        // re-resolved per flush specifically because it may be Scoped.
        using var initScope = this.ScopeFactory.CreateScope();
        this.StateProvider = initScope.ServiceProvider.GetRequiredService<TStateProvider>();

        this.queueProcessorTask = Task.Run(this.QueueProcessorAsync);
    }

    /// <inheritdoc/>
    public int AddQueueBufferLength { get; set; } = 100;

    /// <inheritdoc/>
    public int AddQueueCount => this.addQueue.Reader.Count;

    /// <inheritdoc/>
    public int AddQueueWaitTime { get; set; } = 100;

    /// <summary>
    /// Gets or sets the grace period allowed for the consumer loop to drain buffered items during
    /// shutdown before it is aborted. Shutdown waits at most twice this value, so a provider that
    /// ignores cancellation can never block disposal indefinitely.
    /// </summary>
    public TimeSpan DrainTimeout { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Gets the dependency injection scope factory.
    /// </summary>
    protected IServiceScopeFactory ScopeFactory { get; }

    /// <summary>
    /// Gets the logging service.
    /// </summary>
    protected ILogger Logger { get; }

    /// <summary>
    /// Gets the state provicer.
    /// </summary>
    protected TStateProvider StateProvider { get; }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await this.DisposeAsyncCore().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc/>
    public void Flush()
    {
        if (this.isCompleted)
        {
            return;
        }

        this.isCompleted = true;
        this.addQueue.Writer.TryComplete();
    }

    /// <inheritdoc/>
    public void EnqueueAdd(TDataType dataObject)
    {
        if (this.isCompleted || !this.addQueue.Writer.TryWrite(dataObject))
        {
            throw new InvalidOperationException("The add queue has been flushed and no longer accepts items.");
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Cancelling the supplied token promptly cancels the internal source, so a pending read, grace
    /// delay or batch write is interrupted instead of only being noticed between batches.
    /// </remarks>
    public void SetCancellationToken(CancellationToken cancellationToken)
    {
        this.cancellationRegistration.Dispose();
        this.cancellationRegistration = cancellationToken.CanBeCanceled
            ? cancellationToken.Register(static state => ((CancellationTokenSource)state!).Cancel(), this.cancellationTokenSource)
            : default;
    }

    /// <summary>
    /// Consumes the queue and flushes buffered items to the provider in batches.
    /// A batch is written when the buffer reaches <see cref="AddQueueBufferLength"/> or when
    /// <see cref="AddQueueWaitTime"/> elapses with at least one item pending. <typeparamref name="TProvider"/>
    /// is resolved fresh from a new DI scope for each batch, rather than held for the processor's
    /// lifetime, so a <c>Scoped</c>-registered provider is never captured past its intended lifetime.
    /// </summary>
    /// <returns>A task that runs for the lifetime of the queue and completes when it is drained or cancelled.</returns>
    protected virtual async Task QueueProcessorAsync()
    {
        try
        {
            var dataList = new List<TDataType>();
            while (await this.addQueue.Reader.WaitToReadAsync(this.cancellationTokenSource.Token).ConfigureAwait(false))
            {
                dataList.Clear();
                while (this.addQueue.Reader.TryRead(out var data))
                {
                    dataList.Add(data);
                    if (dataList.Count >= this.AddQueueBufferLength)
                    {
                        break;
                    }
                }

                if (dataList.Count == 0)
                {
                    continue;
                }

                // Give the remaining items a grace period to accumulate before writing, so a
                // partial batch is not written per-item under low throughput.
                if (dataList.Count < this.AddQueueBufferLength && this.AddQueueWaitTime > 0)
                {
                    await Task.Delay(this.AddQueueWaitTime, this.cancellationTokenSource.Token).ConfigureAwait(false);
                    while (this.addQueue.Reader.TryRead(out var more))
                    {
                        dataList.Add(more);
                    }
                }

                var scope = this.ScopeFactory.CreateAsyncScope();
                try
                {
                    var provider = scope.ServiceProvider.GetRequiredService<TProvider>();
                    await this.WriteBatchAsync(provider, dataList).ConfigureAwait(false);
                }
                finally
                {
                    await scope.DisposeAsync().ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Shutdown or host cancellation: the consumer loop is ending.
        }
        catch (Exception e)
        {
            // Never let the consumer task fault silently; a fault raised before the first write
            // would otherwise surface only when the processor is disposed.
            this.Logger.LogError(e, "The add-queue processor stopped unexpectedly. {message}", e.Message);
        }
    }

    /// <summary>
        /// Signals completion and awaits the consumer loop so in-flight batches are not lost, then
        /// aborts it if it does not drain within <see cref="DrainTimeout"/>.
        /// </summary>
        /// <returns>A task that completes when the consumer loop has drained or has been abandoned.</returns>
        protected virtual async ValueTask DisposeAsyncCore()
        {
            // Signal completion so the consumer drains any buffered items and then exits. The token is
            // not cancelled up front, so a well-behaved provider flushes in-flight batches instead of
            // losing them; cancellation is used only as a bounded backstop in AwaitDrainOrAbortAsync.
            this.Flush();

            try
            {
                await this.AwaitDrainOrAbortAsync().ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                this.Logger.LogError(e, "The queue processor task faulted during shutdown. {message}", e.Message);
            }

            this.queueProcessorTask = null;
            await this.cancellationRegistration.DisposeAsync().ConfigureAwait(false);
            this.cancellationTokenSource.Dispose();
        }

    /// <summary>
    /// Requests cancellation of a source, using <c>CancelAsync</c> on the frameworks that provide it.
    /// </summary>
    /// <param name="source">The source to cancel.</param>
    /// <returns>A task that completes when cancellation has been requested.</returns>
    private static Task CancelSourceAsync(CancellationTokenSource source)
    {
#if NET8_0_OR_GREATER
        return source.CancelAsync();
#else
        source.Cancel();
        return Task.CompletedTask;
#endif
    }

    /// <summary>
    /// Waits for the consumer loop to drain, aborting it after <see cref="DrainTimeout"/> and giving it a
    /// further <see cref="DrainTimeout"/> to observe the abort. Shutdown is never blocked indefinitely,
    /// even when the provider ignores cancellation.
    /// </summary>
    /// <returns>A task that completes when the consumer has stopped, or when waiting is abandoned.</returns>
    private async Task AwaitDrainOrAbortAsync()
    {
        if (this.queueProcessorTask is null)
        {
            return;
        }

        // VSTHRD003: queueProcessorTask is the long-running consumer this instance started in its own
        // constructor, and every await in this library uses ConfigureAwait(false), so the
        // synchronization-context deadlock the rule guards against cannot occur here.
#pragma warning disable VSTHRD003
        using var drainTimeout = new CancellationTokenSource();
        if (await Task.WhenAny(this.queueProcessorTask, Task.Delay(this.DrainTimeout, drainTimeout.Token)).ConfigureAwait(false) == this.queueProcessorTask)
        {
            await CancelSourceAsync(drainTimeout).ConfigureAwait(false);
            await this.queueProcessorTask.ConfigureAwait(false);
            return;
        }

        this.Logger.LogWarning("The add-queue processor did not drain within {timeout}; aborting it.", this.DrainTimeout);
        await CancelSourceAsync(this.cancellationTokenSource).ConfigureAwait(false);

        using var abortTimeout = new CancellationTokenSource();
        if (await Task.WhenAny(this.queueProcessorTask, Task.Delay(this.DrainTimeout, abortTimeout.Token)).ConfigureAwait(false) == this.queueProcessorTask)
        {
            await CancelSourceAsync(abortTimeout).ConfigureAwait(false);
            await this.queueProcessorTask.ConfigureAwait(false);
            return;
        }
#pragma warning restore VSTHRD003

        // The provider is ignoring cancellation. Stop waiting so shutdown cannot hang, and observe the
        // task so a fault raised after shutdown will not go unobserved.
        this.Logger.LogWarning("The add-queue processor ignored cancellation; shutdown will not wait for it.");
        _ = this.queueProcessorTask.ContinueWith(
            task => this.Logger.LogError(task.Exception, "The add-queue processor faulted after shutdown was abandoned."),
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted,
            TaskScheduler.Default);
    }

    /// <summary>
    /// Writes a single batch to the provider. A failed batch is logged and swallowed so it does not
    /// kill the consumer loop.
    /// </summary>
    /// <param name="provider">The provider to write the batch to, scoped to this batch only.</param>
    /// <param name="dataList">The batch to write.</param>
    /// <returns>A task that completes when the batch has been written.</returns>
    private async Task WriteBatchAsync(TProvider provider, List<TDataType> dataList)
    {
        try
        {
            await provider.AddRangeAsync(dataList, this.cancellationTokenSource.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception e)
        {
            this.Logger.LogError(e, "Failed to write a batch of {count} items to the data source. {message}", dataList.Count, e.Message);
        }
    }
}
