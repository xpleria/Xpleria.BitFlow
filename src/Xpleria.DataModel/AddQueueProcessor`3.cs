// -------------------------------------------------------------------------------
// <copyright file="AddQueueProcessor`3.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.Providers
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Lamar;
    using Microsoft.Extensions.Logging;
    using Xpleria.DataModel.Receivers;
    using Xpleria.DataModel.StateProviders;

    /// <summary>
    /// The base class for a provider of a read-only type of data.
    /// </summary>
    /// <typeparam name="TKey">The type of key used by the model.</typeparam>
    /// <typeparam name="TDataType">The type of data that the provider manages.</typeparam>
    /// <typeparam name="TProvider">The type of the provider for the data type.</typeparam>
    /// <typeparam name="TStateProvider">The type of the state provider that manages the state for the data type.</typeparam>
    public class AddQueueProcessor<TKey, TDataType, TProvider, TStateProvider> : IAddQueueProcessor<TDataType>, IDisposable
        where TProvider : IReadOnlyDataProvider<TKey, TDataType>
        where TStateProvider : IReadOnlyStateProvider<TDataType>
    {
        private readonly CancellationTokenSource cancellationTokenSource = new();
        private Task? queueProcessorTask;
        private CancellationToken? cancellationToken;

        /// <summary>
        /// Initializes a new instance of the <see cref="AddQueueProcessor{TKey, TDataType, TReceiver, TStateProvider}"/> class.
        /// </summary>
        /// <param name="container">The IoC Container.</param>
        /// <param name="logger">The logging service.</param>
        public AddQueueProcessor(IContainer container, ILogger<AddQueueProcessor<TKey, TDataType, TProvider, TStateProvider>> logger)
        {
            this.Container = container ?? throw new ArgumentNullException(nameof(container));
            this.Logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.Provider = this.Container.GetInstance<TProvider>();
            this.StateProvider = this.Container.GetInstance<TStateProvider>();

            this.StartQueueProcessorTask();
        }

        /// <inheritdoc/>
        public int AddQueueBufferLength { get; set; } = 100;

        /// <inheritdoc/>
        public int AddQueueCount => this.AddQueue.Count;

        /// <inheritdoc/>
        public int AddQueueWaitTime { get; set; } = 100;

        /// <summary>
        /// Gets the wait handle for the add queue.
        /// </summary>
        protected EventWaitHandle AddQueueWaitHandle { get; } = new EventWaitHandle(false, EventResetMode.ManualReset);

        /// <summary>
        /// Gets the add queue.
        /// </summary>
        protected ConcurrentQueue<TDataType> AddQueue { get; } = new ConcurrentQueue<TDataType>();

        /// <summary>
        /// Gets the IoC Container.
        /// </summary>
        protected IContainer Container { get; }

        /// <summary>
        /// Gets the logging service.
        /// </summary>
        protected ILogger Logger { get; }

        /// <summary>
        /// Gets the provicer.
        /// </summary>
        protected TProvider Provider { get; private set; }

        /// <summary>
        /// Gets the state provicer.
        /// </summary>
        protected TStateProvider StateProvider { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <inheritdoc/>
        public void EnqueueAdd(TDataType dataObject)
        {
            this.AddQueue.Enqueue(dataObject);
            if (this.AddQueue.Count >= this.AddQueueBufferLength)
            {
                this.AddQueueWaitHandle.Set();
            }
        }

        /// <inheritdoc/>
        public void SetCancellationToken(CancellationToken cancellationToken)
        {
            this.cancellationToken = cancellationToken;
        }

        /// <summary>
        /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
        /// </summary>
        /// <param name="disposing">Whether the object is being disposed.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                this.cancellationTokenSource.Cancel();
                this.AddQueueWaitHandle.Dispose();
                try
                {
                    this.queueProcessorTask?.Wait(this.AddQueueWaitTime + 100);
                    this.queueProcessorTask?.Dispose();
                }
                catch (ThreadAbortException)
                {
                }
            }
        }

        /// <summary>
        /// A method with an infinte loop that processes the queue.
        /// </summary>
        protected virtual void QueueProcessor()
        {
            this.Provider = this.Container.GetInstance<TProvider>();

            var dataList = new List<TDataType>();
            while (!this.cancellationTokenSource.Token.IsCancellationRequested && this.cancellationToken?.IsCancellationRequested != true)
            {
                if (this.AddQueueWaitHandle.WaitOne(this.AddQueueWaitTime))
                {
                    this.AddQueueWaitHandle.Reset();
                }

                if (!this.AddQueue.IsEmpty)
                {
                    while (this.AddQueue.TryDequeue(out var data))
                    {
                        dataList.Add(data);
                    }

                    this.Provider.AddRange(dataList);
                }
            }
        }

        private void StartQueueProcessorTask()
        {
            this.queueProcessorTask = Task.Factory.StartNew(() => this.QueueProcessor(), TaskCreationOptions.LongRunning);
        }
    }
}
