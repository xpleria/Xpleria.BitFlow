// -------------------------------------------------------------------------------
// <copyright file="IOrderedSnapshotSource`1.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// A provider that can hand out a snapshot of all its items in step with its ordered receiver
/// notifications. Real-time hubs use it to send a new connection its initial list without a gap
/// or a stale overwrite: every notification for a write the snapshot contains is delivered before
/// the snapshot, every later one after it.
/// </summary>
/// <typeparam name="TDataType">The data type.</typeparam>
public interface IOrderedSnapshotSource<TDataType>
{
    /// <summary>
    /// Takes a snapshot of all items inside the provider's gate and queues
    /// <paramref name="deliver"/> on the ordered notification queue, then waits until it has run.
    /// </summary>
    /// <param name="deliver">Receives the snapshot on the notification worker.</param>
    /// <param name="cancellationToken">Cancels taking the snapshot and the wait.</param>
    /// <returns>A task that completes when <paramref name="deliver"/> has completed.</returns>
    Task DeliverSnapshotInOrderAsync(Func<IReadOnlyList<TDataType>, CancellationToken, Task> deliver, CancellationToken cancellationToken = default);
}
