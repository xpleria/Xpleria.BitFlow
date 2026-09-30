// -------------------------------------------------------------------------------
// <copyright file="IDbProvider`2.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore.Providers;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Xpleria.BitFlow.Providers;

/// <summary>
/// A generic interface for all data providers.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public interface IDbProvider<TKey, TEntity> : IDataProvider<TKey, TEntity>
{
    /// <summary>
    /// Executes the given query and returns an enumerable of the result.
    /// </summary>
    /// <param name="query">A function that executes the query.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An <see cref="IEnumerable{TDataType}"/> that contains elements from the
    /// data set that is a result of the executed query.</returns>
    IAsyncEnumerable<TEntity> ExecuteQueryAsync(Func<IQueryable<TEntity>, IQueryable<TEntity>> query, CancellationToken cancellationToken = default);
}
