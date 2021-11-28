// -------------------------------------------------------------------------------
// <copyright file="IAddQueueProcessor`1.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel
{
    using System.Collections.Generic;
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
        /// <param name="model">The data to be added.</param>
        void EnqueueAdd(TDataType model);

        /// <summary>
        /// Sets the cancellation token.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        void SetCancellationToken(CancellationToken cancellationToken);
    }
}
