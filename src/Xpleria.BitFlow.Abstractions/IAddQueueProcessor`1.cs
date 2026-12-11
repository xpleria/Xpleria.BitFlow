// -------------------------------------------------------------------------------
// <copyright file="IAddQueueProcessor`1.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow;

using System.Threading;

/// <summary>
/// The base interface for a state provider.
/// </summary>
/// <typeparam name="TDataType">The data type for which the state is managed.</typeparam>
public interface IAddQueueProcessor<TDataType>
{
    /// <summary>
    /// Gets or sets the maximum number of objects to be kept in the queue
    /// after which the objects will be written onto the data source.
    /// </summary>
    int AddQueueBufferLength { get; set; }

    /// <summary>
    /// Gets the number of items in the add queue.
    /// </summary>
    int AddQueueCount { get; }

    /// <summary>
    /// Gets or sets the write timeout in milliseconds after which the objects
    /// in the add queue will be written onto the data source.
    /// </summary>
    int AddQueueWaitTime { get; set; }

    /// <summary>
    /// Enqueues an item to be added.
    /// </summary>
    /// <param name="dataObject">The data to be added.</param>
    /// <exception cref="System.InvalidOperationException">Thrown when the queue has been flushed.</exception>
    void EnqueueAdd(TDataType dataObject);

    /// <summary>
    /// Flushes the add queue and completes it. No further items can be enqueued afterwards.
    /// </summary>
    void Flush();

    /// <summary>
    /// Sets the cancellation token. Cancelling it promptly aborts any pending read, grace delay or batch
    /// write.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    void SetCancellationToken(CancellationToken cancellationToken);
}
