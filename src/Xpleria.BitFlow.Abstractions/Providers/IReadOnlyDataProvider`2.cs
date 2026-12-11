// -------------------------------------------------------------------------------
// <copyright file="IReadOnlyDataProvider`2.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// A generic interface for a provider that handles read-only data.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
/// <typeparam name="TDataType">The type of data managed by the provider.</typeparam>
public interface IReadOnlyDataProvider<TKey, TDataType>
{
    /// <summary>
    /// Adds the given data to the data source asynchronously.
    /// </summary>
    /// <param name="dataObject">The data that was received.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The generated key.</returns>
    Task<TKey> AddAsync(TDataType dataObject, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a collection of items to the data source asynchronously.
    /// </summary>
    /// <param name="dataObjects">The data objects to be added.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of objects that were successfully added.</returns>
    Task<int> AddRangeAsync(IEnumerable<TDataType> dataObjects, CancellationToken cancellationToken = default);

    /// <summary>
    /// Queries the data models asynchronously and returns a streaming result.
    /// </summary>
    /// <param name="options">The filter and query to apply; <see langword="null"/> returns every model.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An asynchronous enumerable of the query result.</returns>
    IAsyncEnumerable<TDataType> ExecuteQueryAsync(DataQueryOptions<TDataType>? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all data entries asynchronously.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An asynchronous enumerable of all data entries.</returns>
    IAsyncEnumerable<TDataType> GetAllAsync(CancellationToken cancellationToken = default);
}

