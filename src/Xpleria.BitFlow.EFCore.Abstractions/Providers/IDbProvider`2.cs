// -------------------------------------------------------------------------------
// <copyright file="IDbProvider`2.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore.Providers;

using System.Collections.Generic;
using System.Threading;
using Xpleria.BitFlow.EFCore.Config;
using Xpleria.BitFlow.Providers;

/// <summary>
/// A generic interface for all data providers.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public interface IDbProvider<TKey, TEntity> : IDataProvider<TKey, TEntity>
{
    /// <summary>
    /// Runs an entity query in the database and streams the results.
    /// </summary>
    /// <param name="options">The entity query; see <see cref="QueryOptions{TEntity}"/> for the composition order.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The matching entities, streamed.</returns>
    IAsyncEnumerable<TEntity> ExecuteQueryAsync(QueryOptions<TEntity> options, CancellationToken cancellationToken = default);
}
