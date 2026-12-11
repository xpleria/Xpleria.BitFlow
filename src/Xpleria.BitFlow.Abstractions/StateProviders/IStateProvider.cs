// -------------------------------------------------------------------------------
// <copyright file="IStateProvider.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.StateProviders;

using System;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// The base interface for a state provider.
/// </summary>
public interface IStateProvider
{
    /// <summary>
    /// Gets a value indicating whether the sensor state variables are initialized.
    /// </summary>
    bool StateVariablesInitialized { get; }

    /// <summary>
    /// Executes the action in a thread-safe environment asynchronously.
    /// </summary>
    /// <param name="action">The asynchronous action.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the action is done.</returns>
    Task ExecuteThreadSafeAsync(Func<Task> action, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes the function in a thread-safe environment asynchronously.
    /// </summary>
    /// <typeparam name="TReturn">The return type of the function.</typeparam>
    /// <param name="func">The asynchronous function.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result of the function.</returns>
    Task<TReturn> ExecuteThreadSafeAsync<TReturn>(Func<Task<TReturn>> func, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes the initialize action asynchronously in a thread-safe environment and sets the
    /// <see cref="StateVariablesInitialized"/> flag to true.
    /// </summary>
    /// <param name="action">The asynchronous initialization action.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when initialization is done.</returns>
    Task InitAsync(Func<Task> action, CancellationToken cancellationToken = default);

    /// <summary>
    /// Queues a notification for ordered background delivery. Notifications run one at a time,
    /// in the order they were queued, on a single background worker and outside the gate of
    /// <see cref="ExecuteThreadSafeAsync(Func{Task}, CancellationToken)"/>. Data providers queue
    /// their receiver callbacks here from inside the gate, so receivers see writes in write order
    /// without holding up the next write.
    /// </summary>
    /// <param name="notification">The notification. Its token is cancelled only when disposal
    /// gives up waiting for the queue to drain.</param>
    void EnqueueNotification(Func<CancellationToken, Task> notification);

    /// <summary>
    /// Waits until every notification queued before this call has been delivered. Do not call
    /// it from inside the gate when a receiver calls back into a gated provider method: the
    /// worker would wait for the gate and the gate for the worker.
    /// </summary>
    /// <param name="cancellationToken">Cancels the wait, not the delivery.</param>
    /// <returns>A task that completes when the earlier notifications are delivered.</returns>
    Task FlushNotificationsAsync(CancellationToken cancellationToken = default);
}
