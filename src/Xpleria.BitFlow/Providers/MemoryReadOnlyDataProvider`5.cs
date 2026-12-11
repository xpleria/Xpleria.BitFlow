// -------------------------------------------------------------------------------
// <copyright file="MemoryReadOnlyDataProvider`5.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xpleria.BitFlow.Receivers;
using Xpleria.BitFlow.SourceGeneration;
using Xpleria.BitFlow.StateProviders;
using Xpleria.BitFlow.Stores;

/// <summary>
/// The base class for a provider of a read-only type of data.
/// </summary>
/// <typeparam name="TKey">The type of key to be used for the data provider.</typeparam>
/// <typeparam name="TDataType">The type of data that the provider manages.</typeparam>
/// <typeparam name="TReceiver">The type of the receiver for the data type.</typeparam>
/// <typeparam name="TDataStore">The type of the data store.</typeparam>
/// <typeparam name="TStateProvider">The type of the state provider that manages the state for the data type.</typeparam>
[GenerateGenericArity(
    receiver: "global::Xpleria.BitFlow.Receivers.IReadOnlyDataReceiver<TDataType>",
    dataStore: "global::Xpleria.BitFlow.Stores.IDataStore<TKey, TDataType>",
    stateProvider: "global::Xpleria.BitFlow.StateProviders.IReadOnlyStateProvider<TDataType>")]
public class MemoryReadOnlyDataProvider<TKey, TDataType, TReceiver, TDataStore, TStateProvider> : ReadOnlyDataProvider<TKey, TDataType, TReceiver, TStateProvider>, IReadOnlyDataProvider<TKey, TDataType>
    where TKey : notnull
    where TReceiver : IReadOnlyDataReceiver<TDataType>
    where TDataStore : IDataStore<TKey, TDataType>
    where TStateProvider : IReadOnlyStateProvider<TDataType>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MemoryReadOnlyDataProvider{TKey, TDataType, TReceiver, TDataStore, TStateProvider}"/> class.
    /// </summary>
    /// <param name="serviceProvider">The dependency injection service provider.</param>
    /// <param name="logger">The logging service.</param>
    public MemoryReadOnlyDataProvider(IServiceProvider serviceProvider, ILogger<MemoryReadOnlyDataProvider<TKey, TDataType, TReceiver, TDataStore, TStateProvider>> logger)
        : base(serviceProvider, logger) => this.DataStore = this.ServiceProvider.GetRequiredService<TDataStore>();

    /// <summary>
    /// Gets the data store for the model.
    /// </summary>
    protected IDataStore<TKey, TDataType> DataStore { get; }

    /// <inheritdoc/>
    public override async Task<TKey> AddAsync(TDataType dataObject, CancellationToken cancellationToken = default)
    {
        return await this.StateProvider.ExecuteThreadSafeAsync(
            async () =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return await this.AddInternalAsync(dataObject, cancellationToken).ConfigureAwait(false);
            },
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public override async Task<int> AddRangeAsync(IEnumerable<TDataType> dataObjects, CancellationToken cancellationToken = default)
    {
        return await this.StateProvider.ExecuteThreadSafeAsync(
            async () =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return await this.AddRangeInternalAsync(dataObjects, cancellationToken).ConfigureAwait(false);
            },
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The options run against a snapshot taken inside the state-provider gate: the result is
    /// materialised before the gate is released, so a lazy <see cref="DataQueryOptions{TDataType}.Query"/>
    /// never reads the store while another call is changing it.
    /// </remarks>
    public override async IAsyncEnumerable<TDataType> ExecuteQueryAsync(DataQueryOptions<TDataType>? options = null, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var result = await this.StateProvider.ExecuteThreadSafeAsync(
            async () =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                IEnumerable<TDataType> items = this.DataStore.Values;
                if (options?.Predicate is not null)
                {
                    items = items.Where(options.Predicate);
                }

                if (options?.Query is not null)
                {
                    items = options.Query(items);
                }

                return items.ToList();
            },
            cancellationToken).ConfigureAwait(false);

        foreach (var item in result)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return item;
        }
    }

    /// <inheritdoc/>
    public override async IAsyncEnumerable<TDataType> GetAllAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        foreach (var item in this.DataStore.Values.ToList())
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return item;
        }
    }

    /// <summary>
    /// Adds the given data to the dictionary. This method does not use
    /// <see cref="StateProvider.ExecuteThreadSafeAsync(Func{Task}, CancellationToken)"/> and hence can be wrapped in it,
    /// when called from a public method. Caution: Do not call a public method when overriding
    /// this method, as it will cause a deadlock.
    /// </summary>
    /// <param name="dataObject">The data to be added to the database.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Returns the ID of the database entry corresponding
    /// to the data that was added.</returns>
    protected virtual async Task<TKey> AddInternalAsync(TDataType dataObject, CancellationToken cancellationToken)
    {
        var id = this.AddToStore(dataObject);
        await this.StateProvider.AddedAsync(dataObject, cancellationToken).ConfigureAwait(false);

        // TODO: Move receiver notification to a separate long running task.
        foreach (var receiver in this.Receivers)
        {
            await receiver.AddedAsync(dataObject, cancellationToken).ConfigureAwait(false);
        }

        return id;
    }

    /// <summary>
    /// Adds the given data to the dictionary. This method does not use
    /// <see cref="StateProvider.ExecuteThreadSafeAsync(Func{Task}, CancellationToken)"/> and hence can be wrapped in it,
    /// when called from a public method. Caution: Do not call a public method when overriding
    /// this method, as it will cause a deadlock.
    /// </summary>
    /// <param name="dataObjects">The data to be added to the database.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Returns the number of rows affected.</returns>
    protected virtual async Task<int> AddRangeInternalAsync(IEnumerable<TDataType> dataObjects, CancellationToken cancellationToken)
    {
        var list = new List<TDataType>();
        foreach (var dataObject in dataObjects)
        {
            this.AddToStore(dataObject);
            list.Add(dataObject);
        }

        await this.StateProvider.AddedRangeAsync(list, cancellationToken).ConfigureAwait(false);

        // TODO: Move receiver notification to a separate long running task.
        foreach (var receiver in this.Receivers)
        {
            await receiver.AddedRangeAsync(list, cancellationToken).ConfigureAwait(false);
        }

        return list.Count;
    }

    /// <summary>
    /// Adds the given data object to the store.
    /// </summary>
    /// <param name="dataObject">The data object.</param>
    /// <returns>The key of the data object that was added.</returns>
    protected virtual TKey AddToStore(TDataType dataObject)
    {
        var id = this.GetNextId(dataObject);
        if (dataObject is IIndexedModel<TKey> indexedModel)
        {
            indexedModel.Id = id;
        }

        this.DataStore.Add(id, dataObject);
        return id;
    }

    /// <summary>
    /// Gets the next ID to be used for insert.
    /// </summary>
    /// <returns>Returns the next ID to be used for insert.</returns>
    /// <exception cref="NotImplementedException">If the type of the key is not supported and the method is not overriden in the derived class.</exception>
    protected virtual TKey GetNextId()
    {
        TKey? id = default;
        switch (id)
        {
            case int:
                return (TKey)Convert.ChangeType(Convert.ToInt32(!this.DataStore.Any() ? 0 : this.DataStore.Keys.Max()) + 1, typeof(TKey));
            case Guid:
            case string:
                return (TKey)Convert.ChangeType(Guid.NewGuid(), typeof(TKey));
        }

        throw new NotImplementedException($"Key generation for type {typeof(TKey)} is not implemented.");
    }

    /// <summary>
    /// Gets the next ID to be used for insert.
    /// </summary>
    /// <param name="dataObject">The data object.</param>
    /// <returns>Returns the next ID to be used for insert.</returns>
    /// <exception cref="NotImplementedException">If the type of the key is not supported and the method is not overriden in the derived class.</exception>
    protected virtual TKey GetNextId(TDataType dataObject)
    {
        if (dataObject is IIndexedModel<TKey> indexedModel && !EqualityComparer<TKey>.Default.Equals(indexedModel.Id, default))
        {
            return indexedModel.Id;
        }

        return this.GetNextId();
    }
}
