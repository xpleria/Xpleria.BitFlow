// -------------------------------------------------------------------------------
// <copyright file="MemoryReadOnlyDataProvider`4.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.Providers
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Lamar;
    using Microsoft.Extensions.Logging;
    using Xpleria.DataModel.Receivers;
    using Xpleria.DataModel.StateProviders;
    using Xpleria.DataModel.Stores;

    /// <summary>
    /// The base class for a provider of a read-only type of data.
    /// </summary>
    /// <typeparam name="TKey">The type of key to be used for the data provider.</typeparam>
    /// <typeparam name="TDataType">The type of data that the provider manages.</typeparam>
    /// <typeparam name="TReceiver">The type of the receiver for the data type.</typeparam>
    /// <typeparam name="TStateProvider">The type of the state provider that manages the state for the data type.</typeparam>
    public class MemoryReadOnlyDataProvider<TKey, TDataType, TReceiver, TStateProvider> : ReadOnlyDataProvider<TKey, TDataType, TReceiver, TStateProvider>, IReadOnlyDataProvider<TKey, TDataType>
        where TKey : notnull
        where TReceiver : IReadOnlyDataReceiver<TDataType>
        where TStateProvider : IReadOnlyStateProvider<TDataType>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryReadOnlyDataProvider{TKey, TDataType, TReceiver, TStateProvider}"/> class.
        /// </summary>
        /// <param name="container">The IoC Container.</param>
        /// <param name="logger">The logging service.</param>
        protected MemoryReadOnlyDataProvider(IContainer container, ILogger<MemoryReadOnlyDataProvider<TKey, TDataType, TReceiver, TStateProvider>> logger)
            : base(container, logger)
        {
            this.DataStore = this.Container.GetInstance<IDataStore<TKey, TDataType>>();
        }

        /// <summary>
        /// Gets the data store for the model.
        /// </summary>
        protected IDataStore<TKey, TDataType> DataStore { get; }

        /// <inheritdoc/>
        public override TKey Add(TDataType dataObject) => this.StateProvider.ExecuteThreadSafe(() => this.AddInternal(dataObject));

        /// <inheritdoc/>
        public override int AddRange(IEnumerable<TDataType> dataObjects) => this.StateProvider.ExecuteThreadSafe(() => this.AddRangeInternal(dataObjects));

        /// <inheritdoc/>
        public override IEnumerable<TDataType> GetAll() => this.StateProvider.ExecuteThreadSafe(() => this.DataStore.Values.ToList().AsEnumerable());

        /// <summary>
        /// Executes the given query in a thread-safe environment and returns an enumerable of the result.
        /// </summary>
        /// <inheritdoc/>
        public override IEnumerable<TDataType> ExecuteQuery(Action<IEnumerable<TDataType>> query)
        {
            var enumerable = Enumerable.Empty<TDataType>();
            if (query is null)
            {
                return enumerable;
            }

            this.StateProvider.ExecuteThreadSafe(() => enumerable = this.ExecuteQueryInternal(query));

            return enumerable;
        }

        /// <inheritdoc/>
        public override IEnumerable<TDataType> Where(Func<TDataType, bool> predicate) => this.StateProvider.ExecuteThreadSafe(() => this.DataStore.Values.ToList().Where(predicate));

        /// <summary>
        /// Adds the given data to the dictionary. This method does not use <see cref="StateProvider.ExecuteThreadSafe(Action)"/>
        /// and hence can be wrapped in it, when called from a public method. Caution: Do not call a public method when overriding
        /// this method, as it will cause a deadlock.
        /// </summary>
        /// <param name="dataObject">The data to be added to the database.</param>
        /// <returns>Returns the ID of the database entry corresponding
        /// to the data that was added.</returns>
        protected virtual TKey AddInternal(TDataType dataObject)
        {
            var id = this.GetNextId();
            if (dataObject is IIndexedModel<TKey> indexedModel)
            {
                indexedModel.Id = id;
            }

            this.DataStore.Add(id, dataObject);
            this.StateProvider.Added(dataObject);

            // TODO: Move receiver notification to a separate long running task.
            foreach (var receiver in this.Receivers)
            {
                receiver.Added(dataObject);
            }

            return id;
        }

        /// <summary>
        /// Adds the given data to the dictionary. This method does not use <see cref="StateProvider.ExecuteThreadSafe(Action)"/>
        /// and hence can be wrapped in it, when called from a public method. Caution: Do not call a public method when overriding
        /// this method, as it will cause a deadlock.
        /// </summary>
        /// <param name="dataObjects">The data to be added to the database.</param>
        /// <returns>Returns the number of rows affected.</returns>
        protected virtual int AddRangeInternal(IEnumerable<TDataType> dataObjects)
        {
            var list = new List<TDataType>();
            foreach (var dataObject in dataObjects)
            {
                var id = this.GetNextId();
                if (dataObject is IIndexedModel<TKey> indexedModel)
                {
                    indexedModel.Id = id;
                }

                this.DataStore.Add(id, dataObject);
                list.Add(dataObject);
            }

            this.StateProvider.AddedRange(list);

            // TODO: Move receiver notification to a separate long running task.
            foreach (var receiver in this.Receivers)
            {
                receiver.AddedRange(list);
            }

            return list.Count;
        }

        /// <summary>
        /// Executes the given query and returns an enumerable of the result.
        /// </summary>
        /// <param name="query">The action that executes the query.</param>
        /// <returns>The given query and returns an enumerable of the result.</returns>
        protected virtual IEnumerable<TDataType> ExecuteQueryInternal(Action<IEnumerable<TDataType>> query)
        {
            IEnumerable<TDataType> enumerable;
            var values = this.DataStore.Values.AsEnumerable();
            query(values);
            enumerable = values.ToList();
            return enumerable;
        }

        /// <summary>
        /// Gets the next ID to be used for insert.
        /// </summary>
        /// <returns>Returns the next ID to be used for insert.</returns>
        protected virtual TKey GetNextId()
        {
            TKey? id = default;
            switch (id)
            {
                case int:
#if NET6_0
#pragma warning disable CS8600 // Converting null literal or possible null value to non-nullable type.
#endif
                    return (TKey)(dynamic)((int)((dynamic)this.DataStore.Keys.Max() ?? 0) + 1);
#if NET6_0
#pragma warning restore CS8600 // Converting null literal or possible null value to non-nullable type.
#endif
                case Guid:
                case string:
                    return (TKey)(dynamic)Guid.NewGuid();
            }

            throw new NotImplementedException($"Key generation for type {typeof(TKey)} is not implemented.");
        }
    }
}
