// -------------------------------------------------------------------------------
// <copyright file="MemoryDataProvider`4.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.Providers
{
    using System;
    using Lamar;
    using Microsoft.Extensions.Logging;
    using Xpleria.DataModel.Receivers;
    using Xpleria.DataModel.StateProviders;
    using Xpleria.DataModel.Stores;

    /// <summary>
    /// The base class for a provider of a read-only type of data.
    /// </summary>
    /// <typeparam name="TKey">The type of key used by the model.</typeparam>
    /// <typeparam name="TDataType">The type of data that the provider manages.</typeparam>
    /// <typeparam name="TReceiver">The type of the receiver for the data type.</typeparam>
    /// <typeparam name="TStateProvider">The type of the state provider that manages the state for the data type.</typeparam>
    public class MemoryDataProvider<TKey, TDataType, TReceiver, TStateProvider> : MemoryReadOnlyDataProvider<TKey, TDataType, TReceiver, TStateProvider>, IDataProvider<TKey, TDataType>
        where TKey : notnull
        where TDataType : class, IDataModel<TKey>
        where TReceiver : IDataReceiver<TDataType>
        where TStateProvider : IStateProvider<TDataType>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryDataProvider{TKey, TDataType, TReceiver, TStateProvider}"/> class.
        /// </summary>
        /// <param name="container">The IoC Container.</param>
        /// <param name="logger">The logging service.</param>
        protected MemoryDataProvider(IContainer container, ILogger<MemoryDataProvider<TKey, TDataType, TReceiver, TStateProvider>> logger)
            : base (container, logger)
        {
        }

        /// <inheritdoc/>
        public override TKey Add(TDataType dataObject) => this.StateProvider.ExecuteThreadSafe(() => this.AddInternal(dataObject));

        /// <inheritdoc/>
        public virtual bool Delete(TKey id) => this.StateProvider.ExecuteThreadSafe(() => this.DeleteInternal(id));

        /// <inheritdoc/>
        public virtual TDataType? GetOne(TKey id) => this.StateProvider.ExecuteThreadSafe(() => this.DataStore.TryGetValue(id, out var data) ? data : default);

        /// <inheritdoc/>
        public virtual bool Update(TDataType dataObject) => this.StateProvider.ExecuteThreadSafe(() => this.UpdateInternal(dataObject));

        /// <summary>
        /// Deletes the data entry from the database corresponding to the given ID. This method does not use <see cref="StateProvider.ExecuteThreadSafe(Action)"/>
        /// and hence can be wrapped in it, when called from a public method. Caution: Do not call a public method when overriding
        /// this method, as it will cause a deadlock.
        /// </summary>
        /// <param name="id">The ID of the data entry that is to be deleted.</param>
        /// <returns>Returns true if the operation was successful, false otherwise.</returns>
        protected virtual bool DeleteInternal(TKey id)
        {
            if (!this.DataStore.ContainsKey(id))
            {
                this.Logger.LogError($"Data object with ID {id} was not found");
                return false;
            }

            var deletedObject = this.DataStore[id];
            this.DataStore.Remove(id);
            this.StateProvider.Deleted(deletedObject);
            foreach (var receiver in this.Receivers)
            {
                receiver.Deleted(deletedObject);
            }

            return true;
        }

        /// <summary>
        /// Updates the given data in the database corresponding to the entry given
        /// by the ID in the data object. This method does not use <see cref="StateProvider.ExecuteThreadSafe(Action)"/>
        /// and hence can be wrapped in it, when called from a public method. Caution: Do not call a public method when overriding
        /// this method, as it will cause a deadlock.
        /// </summary>
        /// <param name="dataObject">The data that is to be updated.</param>
        /// <returns>Returns true if the operation was successful, false otherwise.</returns>
        protected virtual bool UpdateInternal(TDataType dataObject)
        {
            if (!this.DataStore.ContainsKey(dataObject.Id))
            {
                this.Logger.LogError($"Data object with ID {dataObject.Id} was not found");
                return false;
            }

            this.DataStore[dataObject.Id] = dataObject;
            this.StateProvider.Updated(dataObject);
            foreach (var receiver in this.Receivers)
            {
                receiver.Updated(dataObject);
            }

            return true;
        }
    }
}
