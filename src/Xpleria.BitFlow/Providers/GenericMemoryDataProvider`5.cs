// -------------------------------------------------------------------------------
// <copyright file="GenericMemoryDataProvider`5.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

using System;
using Lamar;
using Microsoft.Extensions.Logging;
using Xpleria.BitFlow.Receivers;
using Xpleria.BitFlow.StateProviders;
using Xpleria.BitFlow.Stores;
using Xpleria.BitFlow.SourceGeneration;

/// <summary>
/// The base class for a provider of a read-only type of data.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
/// <typeparam name="TDataType">The type of data that the provider manages.</typeparam>
/// <typeparam name="TReceiver">The type of the receiver for the data type.</typeparam>
/// <typeparam name="TDataStore">The type of the data store.</typeparam>
/// <typeparam name="TStateProvider">The type of the state provider that manages the state for the data type.</typeparam>
/// <remarks>
/// Initializes a new instance of the <see cref="GenericMemoryDataProvider{TKey, TDataType, TReceiver, TDataStore, TStateProvider}"/> class.
/// </remarks>
/// <param name="container">The IoC Container.</param>
/// <param name="logger">The logging service.</param>
[GenerateGenericArity(
    receiver: "global::Xpleria.BitFlow.Receivers.IDataReceiver<TDataType>",
    dataStore: "global::Xpleria.BitFlow.Stores.IDataStore<TKey, TDataType>",
    stateProvider: "global::Xpleria.BitFlow.StateProviders.IStateProvider<TDataType>")]
public class GenericMemoryDataProvider<TKey, TDataType, TReceiver, TDataStore, TStateProvider>(IContainer container, ILogger<GenericMemoryDataProvider<TKey, TDataType, TReceiver, TDataStore, TStateProvider>> logger)
    : MemoryReadOnlyDataProvider<TKey, TDataType, TReceiver, TDataStore, TStateProvider>(container, logger), IDataProvider<TKey, TDataType>
    where TKey : notnull
    where TReceiver : IDataReceiver<TDataType>
    where TDataStore : IDataStore<TKey, TDataType>
    where TStateProvider : IStateProvider<TDataType>
{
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
        if (!this.DataStore.TryGetValue(id, out var value))
        {
            this.Logger.LogError("Data object with ID {id} was not found", id);
            return false;
        }

        var deletedObject = value;
        this.DataStore.Remove(id);
        this.StateProvider.Deleted(deletedObject);
        foreach (var receiver in this.Receivers)
        {
            receiver.Deleted(deletedObject);
        }

        return true;
    }

    /// <summary>
    /// Gets the ID for the given data object. Override this method if the data object is not <see cref="IIndexedModel{TKey}"/>.
    /// </summary>
    /// <param name="dataObject">The data object.</param>
    /// <returns>The ID for the given data object.</returns>
    /// <exception cref="NotImplementedException">If the data object is not <see cref="IIndexedModel{TKey}"/>.</exception>
    protected virtual TKey GetId(TDataType dataObject)
    {
        if (dataObject is IIndexedModel<TKey> indexedModel)
        {
            return indexedModel.Id;
        }

        throw new NotImplementedException($"GetId(TDataType dataObject) in type {this.GetType().FullName} is not implemented for non-indexed data type {typeof(TDataType).FullName}");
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
        var id = this.GetId(dataObject);
        if (!this.DataStore.ContainsKey(id))
        {
            this.Logger.LogError("Data object with ID {id} was not found", id);
            return false;
        }

        this.DataStore[id] = dataObject;
        this.StateProvider.Updated(dataObject);
        foreach (var receiver in this.Receivers)
        {
            receiver.Updated(dataObject);
        }

        return true;
    }
}