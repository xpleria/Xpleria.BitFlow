// -------------------------------------------------------------------------------
// <copyright file="ReadOnlyDataProvider`4.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.Providers
{
    using System;
    using System.Collections.Generic;
    using Lamar;
    using Microsoft.Extensions.Logging;
    using Xpleria.DataModel.Receivers;
    using Xpleria.DataModel.StateProviders;

    /// <summary>
    /// The base class for a provider of a read-only type of data.
    /// </summary>
    /// <typeparam name="TKey">The type of key to be used for the data provider.</typeparam>
    /// <typeparam name="TDataType">The type of data that the provider manages.</typeparam>
    /// <typeparam name="TReceiver">The type of the receiver for the data type.</typeparam>
    /// <typeparam name="TStateProvider">The type of the state provider that manages the state for the data type.</typeparam>
    public abstract class ReadOnlyDataProvider<TKey, TDataType, TReceiver, TStateProvider> : IReadOnlyDataProvider<TKey, TDataType>
        where TReceiver : IReadOnlyDataReceiver<TDataType>
        where TStateProvider : IReadOnlyStateProvider<TDataType>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ReadOnlyDataProvider{TKey, TDataType, TReceiver, TStateProvider}"/> class.
        /// </summary>
        /// <param name="container">The IoC Container.</param>
        /// <param name="logger">The logging service.</param>
        protected ReadOnlyDataProvider(IContainer container, ILogger<ReadOnlyDataProvider<TKey, TDataType, TReceiver, TStateProvider>> logger)
        {
            this.Container = container ?? throw new ArgumentNullException(nameof(container));
            this.Logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.StateProvider = this.Container.GetInstance<TStateProvider>();

            // TODO: Add try catch
            this.Receivers = this.Container.GetAllInstances<TReceiver>();

            if (!this.StateProvider.StateVariablesInitialized)
            {
                this.StateProvider.ExecuteThreadSafe(() => this.InitializeStateVariables());
            }
        }

        /// <summary>
        /// Gets the IoC Container.
        /// </summary>
        protected IContainer Container { get; }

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

        /// <inheritdoc/>
        public abstract TKey? Add(TDataType dataObject);

        /// <inheritdoc/>
        public abstract int AddRange(IEnumerable<TDataType> dataObject);

        /// <inheritdoc/>
        public abstract IEnumerable<TDataType> ExecuteQuery(Action<IEnumerable<TDataType>> query);

        /// <inheritdoc/>
        public abstract IEnumerable<TDataType> GetAll();

        /// <inheritdoc/>
        public abstract IEnumerable<TDataType> Where(Func<TDataType, bool> predicate);

        /// <summary>
        /// This method is called inside the state provider lock and is called only once.
        /// Override this method to initialize state provider properties.
        /// </summary>
        protected virtual void InitializeStateVariables()
        {
        }
    }
}
