// -------------------------------------------------------------------------------
// <copyright file="GenericMemoryDataProvider`5.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

using System;
using System.Threading;
using System.Threading.Tasks;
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
/// <param name="serviceProvider">The dependency injection service provider.</param>
/// <param name="logger">The logging service.</param>
[GenerateGenericArity(
    receiver: "global::Xpleria.BitFlow.Receivers.IDataReceiver<TDataType>",
    dataStore: "global::Xpleria.BitFlow.Stores.IDataStore<TKey, TDataType>",
    stateProvider: "global::Xpleria.BitFlow.StateProviders.IStateProvider<TDataType>")]
public class GenericMemoryDataProvider<TKey, TDataType, TReceiver, TDataStore, TStateProvider>(IServiceProvider serviceProvider, ILogger<GenericMemoryDataProvider<TKey, TDataType, TReceiver, TDataStore, TStateProvider>> logger)
    : MemoryReadOnlyDataProvider<TKey, TDataType, TReceiver, TDataStore, TStateProvider>(serviceProvider, logger), IDataProvider<TKey, TDataType>
    where TKey : notnull
    where TReceiver : IDataReceiver<TDataType>
    where TDataStore : IDataStore<TKey, TDataType>
    where TStateProvider : IStateProvider<TDataType>
{
    /// <inheritdoc/>
    public override async Task<TKey> AddAsync(TDataType dataObject, CancellationToken cancellationToken = default) => await this.StateProvider.ExecuteThreadSafeAsync(
        async () =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return await this.AddInternalAsync(dataObject, cancellationToken).ConfigureAwait(false);
        },
        cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public virtual async Task<bool> DeleteAsync(TKey id, CancellationToken cancellationToken = default) => await this.StateProvider.ExecuteThreadSafeAsync(
        async () =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return await this.DeleteInternalAsync(id, cancellationToken).ConfigureAwait(false);
        },
        cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public virtual async Task<TDataType?> GetOneAsync(TKey id, CancellationToken cancellationToken = default) => await this.StateProvider.ExecuteThreadSafeAsync(
        async () =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return this.DataStore.TryGetValue(id, out var data) ? data : default;
        },
        cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public virtual async Task<bool> UpdateAsync(TDataType dataObject, CancellationToken cancellationToken = default) => await this.StateProvider.ExecuteThreadSafeAsync(
        async () =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return await this.UpdateInternalAsync(dataObject, cancellationToken).ConfigureAwait(false);
        },
        cancellationToken).ConfigureAwait(false);

    /// <summary>
    /// Deletes the data entry from the store corresponding to the given ID. This method does not use
    /// <see cref="StateProvider.ExecuteThreadSafeAsync(Func{Task}, CancellationToken)"/> and hence can be wrapped in it,
    /// when called from a public method. Caution: Do not call a public method when overriding
    /// this method, as it will cause a deadlock.
    /// </summary>
    /// <param name="id">The ID of the data entry that is to be deleted.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Returns true if the operation was successful, false otherwise.</returns>
    protected virtual async Task<bool> DeleteInternalAsync(TKey id, CancellationToken cancellationToken)
    {
        if (!this.DataStore.TryGetValue(id, out var value))
        {
            this.Logger.LogError("Data object with ID {id} was not found", id);
            return false;
        }

        var deletedObject = value;
        this.DataStore.Remove(id);
        await this.StateProvider.DeletedAsync(deletedObject, cancellationToken).ConfigureAwait(false);

        // Receiver notification is deliberately sequential: AddQueueProcessor relies on
        // notification order being preserved. Do not switch to Task.WhenAll.
        foreach (var receiver in this.Receivers)
        {
            await receiver.DeletedAsync(deletedObject, cancellationToken).ConfigureAwait(false);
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
    /// Updates the given data in the store corresponding to the entry given
    /// by the ID in the data object. This method does not use
    /// <see cref="StateProvider.ExecuteThreadSafeAsync(Func{Task}, CancellationToken)"/> and hence can be wrapped in it,
    /// when called from a public method. Caution: Do not call a public method when overriding
    /// this method, as it will cause a deadlock.
    /// </summary>
    /// <param name="dataObject">The data that is to be updated.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Returns true if the operation was successful, false otherwise.</returns>
    protected virtual async Task<bool> UpdateInternalAsync(TDataType dataObject, CancellationToken cancellationToken)
    {
        var id = this.GetId(dataObject);
        if (!this.DataStore.ContainsKey(id))
        {
            this.Logger.LogError("Data object with ID {id} was not found", id);
            return false;
        }

        this.DataStore[id] = dataObject;
        await this.StateProvider.UpdatedAsync(dataObject, cancellationToken).ConfigureAwait(false);

        // Receiver notification is deliberately sequential: AddQueueProcessor relies on
        // notification order being preserved. Do not switch to Task.WhenAll.
        foreach (var receiver in this.Receivers)
        {
            await receiver.UpdatedAsync(dataObject, cancellationToken).ConfigureAwait(false);
        }

        return true;
    }
}
