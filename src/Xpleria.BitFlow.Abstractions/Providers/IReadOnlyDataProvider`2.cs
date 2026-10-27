// -------------------------------------------------------------------------------
// <copyright file="IReadOnlyDataProvider`2.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

using System;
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
    /// <param name="dataObject">The list of data objects to be added.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of objects that were successfully added.</returns>
    Task<int> AddRangeAsync(IEnumerable<TDataType> dataObject, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes the given query asynchronously and returns a streaming result.
    /// </summary>
    /// <param name="query">A function that transforms the query.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An asynchronous enumerable of the query result.</returns>
    IAsyncEnumerable<TDataType> ExecuteQueryAsync(Func<IEnumerable<TDataType>, IEnumerable<TDataType>> query, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all data entries asynchronously.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An asynchronous enumerable of all data entries.</returns>
    IAsyncEnumerable<TDataType> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Filters a sequence of values based on a predicate asynchronously.
    /// </summary>
    /// <param name="predicate">A function to test each element for a condition.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The filtered query result.</returns>
    IAsyncEnumerable<TDataType> WhereAsync(Func<TDataType, bool> predicate, CancellationToken cancellationToken = default);
}

