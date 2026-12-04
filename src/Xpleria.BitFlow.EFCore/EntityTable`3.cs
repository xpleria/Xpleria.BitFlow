// -------------------------------------------------------------------------------
// <copyright file="EntityTable`3.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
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
    public virtual IQueryable<TEntity> AsQueryable(bool includeRelatedEntities = false)
    {
        var dbSet = this.GetDbContext().Set<TEntity>();
        return includeRelatedEntities ? this.Include(dbSet) : dbSet;
    }

    /// <inheritdoc/>
    public virtual async Task DeleteAsync(TKey id, bool softDelete = true, bool includeRelatedEntities = false, CancellationToken cancellationToken = default)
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
        if (entity is null || !await this.DeleteHookAsync(entity, softDelete, includeRelatedEntities, cancellationToken).ConfigureAwait(false))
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
        options ??= new QueryOptions<TEntity>();
        IQueryable<TEntity> query = this.AsQueryable(options.IncludeRelatedEntities);
        query = options.OrderBy?.Invoke(query) ?? query.OrderByDescending(entity => entity.LastUpdated);
        if (options.LastUpdated is DateTime lastUpdated)
        {
            query = query.Where(entity => entity.LastUpdated > lastUpdated.ToUniversalTime());
        }

        // Without a predicate the limit can run in the database. With one, the predicate is a
        // client-side delegate, so the limit has to count matches as they are yielded — taking
        // the first Count rows and filtering them afterwards would return fewer than Count.
        if (options.Count > 0 && options.Predicate is null)
        {
            query = query.Take(options.Count);
        }

        var yielded = 0;
        await foreach (var entity in query.AsAsyncEnumerable().WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            if (options.Predicate is null || options.Predicate(entity))
            {
                yield return await this.GetHookAsync(entity, cancellationToken).ConfigureAwait(false);
                if (options.Count > 0 && ++yielded >= options.Count)
                {
                    yield break;
                }
            }
        }
    }

    /// <inheritdoc/>
    public virtual async Task<TEntity?> GetOneAsync(TKey id, bool includeRelatedEntities = false, CancellationToken cancellationToken = default)
    {
        try
        {
            var entity = await this.AsQueryable(includeRelatedEntities)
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
    public virtual async Task UpdateAsync(TEntity entity, bool includeRelatedEntities = false, CancellationToken cancellationToken = default)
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

        var trackedEntity = await this.GetOneAsync(entity.Id, includeRelatedEntities, cancellationToken).ConfigureAwait(false);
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

    /// <summary>Filters a query before execution.</summary>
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
    /// <param name="includeRelatedEntities">Whether related entities are included.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/> when the operation may proceed.</returns>
    protected virtual Task<bool> DeleteHookAsync(TEntity entity, bool softDelete = true, bool includeRelatedEntities = false, CancellationToken cancellationToken = default) => Task.FromResult(true);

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
