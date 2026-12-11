// -------------------------------------------------------------------------------
// <copyright file="IEntityTable`2.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xpleria.BitFlow.EFCore.Config;

/// <summary>Provides asynchronous access to an entity table.</summary>
/// <typeparam name="TKey">The entity key type.</typeparam>
/// <typeparam name="TEntity">The entity type.</typeparam>
public interface IEntityTable<TKey, TEntity>
{
    /// <summary>Gets the configuration for this table.</summary>
    ITableConfig TableConfig { get; }

    /// <summary>Adds an entity to the change tracker.</summary>
    /// <param name="entity">The entity to add.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes after tracking the entity.</returns>
    Task AddAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>Adds entities to the change tracker.</summary>
    /// <param name="entities">The entities to add.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes after tracking the entities.</returns>
    Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);

    /// <summary>Deletes an entity, either softly or permanently.</summary>
    /// <param name="id">The entity key.</param>
    /// <param name="softDelete">Whether to mark the entity as deleted instead of removing it.</param>
    /// <param name="options">Options handed to the delete hook (no query property changes which row is deleted).</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes after applying the deletion.</returns>
    Task DeleteAsync(TKey id, bool softDelete = true, QueryOptions<TEntity>? options = null, CancellationToken cancellationToken = default);

    /// <summary>Composes a query from the options without executing it.</summary>
    /// <param name="options">The query options; every property is applied, in the order documented on <see cref="QueryOptions{TEntity}"/>. No default ordering is added.</param>
    /// <returns>The composed query.</returns>
    IQueryable<TEntity> AsQueryable(QueryOptions<TEntity>? options = null);

    /// <summary>Gets one entity by its key.</summary>
    /// <param name="id">The entity key.</param>
    /// <param name="options">Reads <see cref="QueryOptions{TEntity}.IncludeRelatedEntities"/> and <see cref="QueryOptions{TEntity}.AsNoTracking"/> only.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The entity, or <see langword="null"/> when it is not found.</returns>
    Task<TEntity?> GetOneAsync(TKey id, QueryOptions<TEntity>? options = null, CancellationToken cancellationToken = default);

    /// <summary>Streams entities matching the supplied query options.</summary>
    /// <param name="options">The query options.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An asynchronous sequence of matching entities.</returns>
    IAsyncEnumerable<TEntity> GetAllAsync(QueryOptions<TEntity>? options = null, CancellationToken cancellationToken = default);

    /// <summary>Saves pending changes.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of affected rows.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>Updates an entity in the change tracker.</summary>
    /// <param name="entity">The entity containing the update.</param>
    /// <param name="options">Reads <see cref="QueryOptions{TEntity}.IncludeRelatedEntities"/> only; the stored entity is always loaded with tracking.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes after applying the update.</returns>
    Task UpdateAsync(TEntity entity, QueryOptions<TEntity>? options = null, CancellationToken cancellationToken = default);
}
