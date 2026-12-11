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
}
