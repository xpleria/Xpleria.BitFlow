// -------------------------------------------------------------------------------
// <copyright file="IDbProvider`3.cs" company="Neil Patrao">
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
/// <typeparam name="TDataType">The type of data managed by the provider.</typeparam>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public interface IDbProvider<TKey, TDataType, TEntity> : IDataProvider<TKey, TDataType>
{
    /// <summary>
    /// Runs an entity query in the database and streams the results mapped to data models.
    /// </summary>
    /// <param name="options">The entity query; see <see cref="QueryOptions{TEntity}"/> for the composition order.
    /// Unlike the data-model overload, this one is required so a parameterless call is never ambiguous.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The matching data models, streamed.</returns>
    IAsyncEnumerable<TDataType> ExecuteQueryAsync(QueryOptions<TEntity> options, CancellationToken cancellationToken = default);

    /// <summary>
    /// Maps the given entity to the data object.
    /// </summary>
    /// <param name="entity">The entity object to be mapped.</param>
    /// <returns>The mapped data object.</returns>
    TDataType Map(TEntity entity);

    /// <summary>
    /// Maps the given data object to the entity.
    /// </summary>
    /// <param name="dataObject">The data object to be mapped.</param>
    /// <returns>The mapped entity object.</returns>
    TEntity Map(TDataType dataObject);
}
