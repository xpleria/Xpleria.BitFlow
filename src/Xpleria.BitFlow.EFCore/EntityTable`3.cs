// -------------------------------------------------------------------------------
// <copyright file="EntityTable`3.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xpleria.BitFlow.EFCore.Config;

/// <summary>An asynchronous table abstraction over an EF Core entity set.</summary>
/// <typeparam name="TKey">The entity key type.</typeparam>
/// <typeparam name="TEntity">The entity type.</typeparam>
/// <typeparam name="TDbContext">The EF Core context type.</typeparam>
/// <param name="serviceProvider">The service provider that resolves <typeparamref name="TDbContext"/>.</param>
/// <param name="logger">The logger.</param>
/// <param name="tableConfig">The table configuration (permitted operations, soft delete).</param>
public abstract class EntityTable<TKey, TEntity, TDbContext>(IServiceProvider serviceProvider, ILogger logger, ITableConfig tableConfig)
    : IEntityTable<TKey, TEntity>
    where TKey : notnull
    where TEntity : class, IEntity<TKey>
    where TDbContext : DbContext
{
    /// <inheritdoc/>
    public ITableConfig TableConfig { get; } = tableConfig;

    /// <summary>Gets the dependency injection service provider.</summary>
    protected IServiceProvider ServiceProvider { get; } = serviceProvider;

    /// <summary>Gets the logger.</summary>
    protected ILogger Logger { get; } = logger;

    /// <inheritdoc/>
    public virtual async Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (entity is not null && await this.AddHookAsync(entity, cancellationToken).ConfigureAwait(false))
        {
            this.GetDbContext().Add(entity);
        }
    }

    /// <inheritdoc/>
    public virtual async Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entities);
        cancellationToken.ThrowIfCancellationRequested();
        var checkedEntities = (await this.AddRangeHookAsync(entities, cancellationToken).ConfigureAwait(false)).ToList();
        if (checkedEntities.Count > 0)
        {
            this.GetDbContext().AddRange(checkedEntities);
        }
    }

    /// <inheritdoc/>
    public virtual IQueryable<TEntity> AsQueryable(QueryOptions<TEntity>? options = null) => this.Compose(options, defaultOrder: false);

    /// <inheritdoc/>
    public virtual async Task DeleteAsync(TKey id, bool softDelete = true, QueryOptions<TEntity>? options = null, CancellationToken cancellationToken = default)
    {
        if (!this.TableConfig.DeleteAllowed)
        {
            throw new InvalidOperationException($"Table config does not allow deleting. {this.GetType().Name}");
        }

        var context = this.GetDbContext();
        var entity = await context.Set<TEntity>()
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(e => id.Equals(e.Id), cancellationToken)
            .ConfigureAwait(false);
        if (entity is null || !await this.DeleteHookAsync(entity, softDelete, options, cancellationToken).ConfigureAwait(false))
        {
            this.Logger.LogError("The entity is either null or the delete hook returned false.");
            return;
        }

        if (softDelete)
        {
            entity.IsDeleted = true;
        }
        else
        {
            context.Set<TEntity>().Remove(entity);
        }
    }

    /// <inheritdoc/>
    public virtual async IAsyncEnumerable<TEntity> GetAllAsync(
        QueryOptions<TEntity>? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // Predicate, ordering, Skip and Count are all part of the database query, so Count limits
        // matching rows (the predicate is an expression and is translated to SQL).
        var query = this.Compose(options, defaultOrder: true);
        await foreach (var entity in query.AsAsyncEnumerable().WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            yield return await this.GetHookAsync(entity, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    public virtual async Task<TEntity?> GetOneAsync(TKey id, QueryOptions<TEntity>? options = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var lookup = new QueryOptions<TEntity>(
                IncludeRelatedEntities: options?.IncludeRelatedEntities ?? false,
                AsNoTracking: options?.AsNoTracking ?? false);
            var entity = await this.AsQueryable(lookup)
                .SingleOrDefaultAsync(entity => entity.Id.Equals(id), cancellationToken)
                .ConfigureAwait(false);
            return entity is null ? null : await this.GetHookAsync(entity, cancellationToken).ConfigureAwait(false);
        }
        catch (ArgumentNullException exception)
        {
            this.Logger.LogError(exception, "An exception occurred when getting the entity with id {id}.", id);
            return null;
        }
    }

    /// <inheritdoc/>
    public virtual async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await this.GetDbContext().SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException exception)
        {
            // Covers DbUpdateConcurrencyException too. Logged for context, then rethrown: a failed
            // write must not be reported to the caller as "0 rows affected".
            this.Logger.LogError(exception, "An exception occurred when saving the database context. {message}", exception.Message);
            throw;
        }
    }

    /// <inheritdoc/>
    public virtual async Task UpdateAsync(TEntity entity, QueryOptions<TEntity>? options = null, CancellationToken cancellationToken = default)
    {
        if (!this.TableConfig.UpdateAllowed)
        {
            throw new InvalidOperationException($"Table config does not allow updating. {this.GetType().Name}");
        }

        if (entity is null)
        {
            this.Logger.LogError("The entity to be updated is null.");
            return;
        }

        // The stored entity must be tracked for the update to be saved, whatever the caller's options say.
        var lookup = new QueryOptions<TEntity>(IncludeRelatedEntities: options?.IncludeRelatedEntities ?? false);
        var trackedEntity = await this.GetOneAsync(entity.Id, lookup, cancellationToken).ConfigureAwait(false);
        if (trackedEntity is null)
        {
            this.Logger.LogError("The entity to be updated was not found in the database.");
            return;
        }

        if (!await this.UpdateHookAsync(trackedEntity, entity, cancellationToken).ConfigureAwait(false))
        {
            this.Logger.LogError("The update hook returned false.");
            return;
        }

        this.GetDbContext().Update(trackedEntity);
    }

    /// <summary>Composes the options into a query, in the order documented on <see cref="QueryOptions{TEntity}"/>.</summary>
    /// <param name="options">The query options; <see langword="null"/> means the whole set.</param>
    /// <param name="defaultOrder">Whether to order by <c>LastUpdated</c> descending when the options give no ordering.</param>
    /// <returns>The composed, unexecuted query.</returns>
    protected virtual IQueryable<TEntity> Compose(QueryOptions<TEntity>? options, bool defaultOrder)
    {
        options ??= new QueryOptions<TEntity>();
        IQueryable<TEntity> query = this.GetDbContext().Set<TEntity>();
        if (options.IncludeRelatedEntities)
        {
            query = this.Include(query);
        }

        if (options.AsNoTracking)
        {
            query = query.AsNoTracking();
        }

        if (options.LastUpdated is DateTime lastUpdated)
        {
            var since = lastUpdated.ToUniversalTime();
            query = query.Where(entity => entity.LastUpdated > since);
        }

        if (options.Predicate is not null)
        {
            query = query.Where(options.Predicate);
        }

        if (options.Query is not null)
        {
            query = options.Query(query);
        }

        if (options.OrderBy is not null)
        {
            query = options.OrderBy(query);
        }
        else if (defaultOrder && options.Query is null)
        {
            query = query.OrderByDescending(entity => entity.LastUpdated);
        }

        if (options.Skip > 0)
        {
            query = query.Skip(options.Skip);
        }

        if (options.Count > 0)
        {
            query = query.Take(options.Count);
        }

        return query;
    }

    /// <summary>Adds related entities to a query; called when <see cref="QueryOptions{TEntity}.IncludeRelatedEntities"/> is set.</summary>
    /// <param name="dbSet">The entity query to enrich.</param>
    /// <returns>The enriched query.</returns>
    protected virtual IQueryable<TEntity> Include(IQueryable<TEntity> dbSet) => dbSet;

    /// <summary>Gets the context object for the database.</summary>
    /// <returns>The database context.</returns>
    protected virtual TDbContext GetDbContext() => this.ServiceProvider.GetRequiredService<TDbContext>();

    /// <summary>Called before adding an entity.</summary>
    /// <param name="entity">The entity to add.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/> when the operation may proceed.</returns>
    protected virtual Task<bool> AddHookAsync(TEntity entity, CancellationToken cancellationToken = default) => Task.FromResult(true);

    /// <summary>Filters entities before adding them.</summary>
    /// <param name="entityList">The candidate entities.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The entities permitted by the hook.</returns>
    protected virtual Task<IEnumerable<TEntity>> AddRangeHookAsync(IEnumerable<TEntity> entityList, CancellationToken cancellationToken = default) => Task.FromResult(entityList.Where(e => true));

    /// <summary>Called before deleting an entity.</summary>
    /// <param name="entity">The entity to delete.</param>
    /// <param name="softDelete">Whether the deletion is soft.</param>
    /// <param name="options">The options the caller passed to <see cref="DeleteAsync"/>, if any.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/> when the operation may proceed.</returns>
    protected virtual Task<bool> DeleteHookAsync(TEntity entity, bool softDelete = true, QueryOptions<TEntity>? options = null, CancellationToken cancellationToken = default) => Task.FromResult(true);

    /// <summary>Transforms a retrieved entity before it is returned.</summary>
    /// <param name="entity">The retrieved entity.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The entity to return.</returns>
    protected virtual Task<TEntity> GetHookAsync(TEntity entity, CancellationToken cancellationToken = default) => Task.FromResult(entity);

    /// <summary>Copies permitted values to the tracked entity before updating.</summary>
    /// <remarks>
    /// The default copies every scalar property of <paramref name="newEntity"/> onto
    /// <paramref name="trackedEntity"/> (EF Core <c>CurrentValues.SetValues</c>). Override to copy
    /// only permitted values, or return <see langword="false"/> to reject the update.
    /// </remarks>
    /// <param name="trackedEntity">The entity tracked by the context.</param>
    /// <param name="newEntity">The incoming entity containing new values.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/> when the operation may proceed.</returns>
    protected virtual Task<bool> UpdateHookAsync(TEntity trackedEntity, TEntity newEntity, CancellationToken cancellationToken = default)
    {
        if (!ReferenceEquals(trackedEntity, newEntity))
        {
            this.GetDbContext().Entry(trackedEntity).CurrentValues.SetValues(newEntity);
        }

        return Task.FromResult(true);
    }
}
