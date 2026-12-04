// -------------------------------------------------------------------------------
// <copyright file="DbProvider`6.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore.Providers;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xpleria.BitFlow;
using Xpleria.BitFlow.Providers;
using Xpleria.BitFlow.Receivers;
using Xpleria.BitFlow.SourceGeneration;
using Xpleria.BitFlow.StateProviders;

/// <summary>An asynchronous provider backed by an EF Core entity table.</summary>
/// <typeparam name="TKey">The model key type.</typeparam>
/// <typeparam name="TDataType">The public data-model type.</typeparam>
/// <typeparam name="TEntity">The database entity type.</typeparam>
/// <typeparam name="TTable">The entity-table type.</typeparam>
/// <typeparam name="TReceiver">The data-receiver type.</typeparam>
/// <typeparam name="TStateProvider">The state-provider type.</typeparam>
/// <param name="serviceProvider">The service provider that resolves the entity table, receivers and state provider.</param>
/// <param name="logger">The logger.</param>
[GenerateGenericArity(
    table: "global::Xpleria.BitFlow.EFCore.IEntityTable<TKey, TEntity>",
    receiver: "global::Xpleria.BitFlow.Receivers.IDataReceiver<TDataType>",
    stateProvider: "global::Xpleria.BitFlow.StateProviders.IStateProvider<TDataType>")]
public abstract class DbProvider<TKey, TDataType, TEntity, TTable, TReceiver, TStateProvider>(IServiceProvider serviceProvider, ILogger<DbProvider<TKey, TDataType, TEntity, TTable, TReceiver, TStateProvider>> logger)
    : DataProvider<TKey, TDataType, TReceiver, TStateProvider>(serviceProvider, logger), IDbProvider<TKey, TDataType, TEntity>
    where TKey : notnull
    where TEntity : class, IBaseEntity<TKey>
    where TDataType : class, IDataModel<TKey>
    where TTable : IEntityTable<TKey, TEntity>
    where TStateProvider : IStateProvider<TDataType>
    where TReceiver : IDataReceiver<TDataType>
{
    /// <summary>Gets the entity table.</summary>
    protected TTable EntityTable => this.ServiceProvider.GetRequiredService<TTable>();

    /// <inheritdoc/>
    public override async Task<TKey> AddAsync(TDataType dataObject, CancellationToken cancellationToken = default) =>
        await this.StateProvider.ExecuteThreadSafeAsync(
            async () => (await this.AddInternalAsync(dataObject, cancellationToken).ConfigureAwait(false)).Id,
            cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public override async Task<int> AddRangeAsync(IEnumerable<TDataType> dataObjects, CancellationToken cancellationToken = default) =>
        await this.StateProvider.ExecuteThreadSafeAsync(
            () => this.AddRangeInternalAsync(dataObjects, cancellationToken),
            cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public override async Task<bool> DeleteAsync(TKey id, CancellationToken cancellationToken = default) =>
        await this.StateProvider.ExecuteThreadSafeAsync(
            () => this.DeleteInternalAsync(id, cancellationToken),
            cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public override async IAsyncEnumerable<TDataType> ExecuteQueryAsync(Func<IEnumerable<TDataType>, IEnumerable<TDataType>> query, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var results = new List<TDataType>();
        await foreach (var item in this.GetAllAsync(cancellationToken).WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            results.Add(item);
        }

        var filtered = query(results.AsEnumerable());
        foreach (var item in filtered)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return item;
        }
    }

    /// <inheritdoc/>
    public async IAsyncEnumerable<TDataType> ExecuteQueryAsync(
        Func<IQueryable<TEntity>, IQueryable<TEntity>> query,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var entities = query(this.EntityTable.AsQueryable());
        await foreach (var entity in entities.AsAsyncEnumerable().WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            yield return this.Map(entity);
        }
    }

    /// <inheritdoc/>
    public override async IAsyncEnumerable<TDataType> GetAllAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var entity in this.EntityTable.GetAllAsync(cancellationToken: cancellationToken).WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            yield return this.Map(entity);
        }
    }

    /// <inheritdoc/>
    public override async Task<TDataType?> GetOneAsync(TKey id, CancellationToken cancellationToken = default) =>
        await this.StateProvider.ExecuteThreadSafeAsync(
            async () =>
            {
                var entity = await this.EntityTable.GetOneAsync(id, cancellationToken: cancellationToken).ConfigureAwait(false);
                return entity is null ? default : this.Map(entity);
            },
            cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public override async Task<bool> UpdateAsync(TDataType dataObject, CancellationToken cancellationToken = default) =>
        await this.StateProvider.ExecuteThreadSafeAsync(
            () => this.UpdateInternalAsync(dataObject, cancellationToken),
            cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public override async IAsyncEnumerable<TDataType> WhereAsync(Func<TDataType, bool> predicate, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        await foreach (var item in this.GetAllAsync(cancellationToken).WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            if (predicate(item))
            {
                yield return item;
            }
        }
    }

    /// <inheritdoc/>
    public async IAsyncEnumerable<TDataType> WhereAsync(Func<TEntity, bool> predicate, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        await foreach (var entity in this.EntityTable.GetAllAsync(cancellationToken: cancellationToken).WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            if (predicate(entity))
            {
                yield return this.Map(entity);
            }
        }
    }

    /// <inheritdoc/>
    public abstract TDataType Map(TEntity entity);

    /// <inheritdoc/>
    public abstract TEntity Map(TDataType dataObject);

    /// <summary>Adds a model and notifies state and receivers in sequence.</summary>
    /// <param name="dataObject">The model to add.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The persisted entity.</returns>
    protected virtual async Task<TEntity> AddInternalAsync(TDataType dataObject, CancellationToken cancellationToken)
    {
        var entity = this.Map(dataObject);
        await this.EntityTable.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        if (await this.EntityTable.SaveChangesAsync(cancellationToken).ConfigureAwait(false) == 0)
        {
            throw new ApplicationException("Unable to add data model to database");
        }

        entity = await this.EntityTable.GetOneAsync(entity.Id, cancellationToken: cancellationToken).ConfigureAwait(false)
            ?? throw new ApplicationException($"Unable to find added entity with ID: {entity.Id}");
        dataObject = this.Map(entity);
        await this.StateProvider.AddedAsync(dataObject, cancellationToken).ConfigureAwait(false);
        foreach (var receiver in this.Receivers)
        {
            await receiver.AddedAsync(dataObject, cancellationToken).ConfigureAwait(false);
        }

        return entity;
    }

    /// <summary>Adds a model range and notifies state and receivers in sequence.</summary>
    /// <param name="dataObjects">The models to add.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of affected rows.</returns>
    protected virtual async Task<int> AddRangeInternalAsync(IEnumerable<TDataType> dataObjects, CancellationToken cancellationToken)
    {
        var models = dataObjects.ToList();
        await this.EntityTable.AddRangeAsync(models.Select(this.Map), cancellationToken).ConfigureAwait(false);
        var affectedRows = await this.EntityTable.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        if (affectedRows > 0)
        {
            await this.StateProvider.AddedRangeAsync(models, cancellationToken).ConfigureAwait(false);
            foreach (var receiver in this.Receivers)
            {
                await receiver.AddedRangeAsync(models, cancellationToken).ConfigureAwait(false);
            }
        }

        return affectedRows;
    }

    /// <summary>Deletes a model and notifies state and receivers in sequence.</summary>
    /// <param name="id">The key of the model to delete.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether a model was deleted.</returns>
    protected virtual async Task<bool> DeleteInternalAsync(TKey id, CancellationToken cancellationToken)
    {
        if (!this.EntityTable.TableConfig.DeleteAllowed)
        {
            return false;
        }

        var entity = await this.EntityTable.GetOneAsync(id, cancellationToken: cancellationToken).ConfigureAwait(false);
        if (entity is null)
        {
            return false;
        }

        var deletedObject = this.Map(entity);
        await this.EntityTable.DeleteAsync(id, softDelete: this.EntityTable.TableConfig.SoftDelete, includeRelatedEntities: false, cancellationToken: cancellationToken).ConfigureAwait(false);
        var deleted = await this.EntityTable.SaveChangesAsync(cancellationToken).ConfigureAwait(false) > 0;
        if (deleted)
        {
            await this.StateProvider.DeletedAsync(deletedObject, cancellationToken).ConfigureAwait(false);
            foreach (var receiver in this.Receivers)
            {
                await receiver.DeletedAsync(deletedObject, cancellationToken).ConfigureAwait(false);
            }
        }

        return deleted;
    }

    /// <summary>Updates a model and notifies state and receivers in sequence.</summary>
    /// <param name="dataObject">The model to update.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether a model was updated.</returns>
    protected virtual async Task<bool> UpdateInternalAsync(TDataType dataObject, CancellationToken cancellationToken)
    {
        if (!this.EntityTable.TableConfig.UpdateAllowed)
        {
            return false;
        }

        var entity = this.Map(dataObject);
        await this.EntityTable.UpdateAsync(entity, includeRelatedEntities: false, cancellationToken: cancellationToken).ConfigureAwait(false);
        var updated = await this.EntityTable.SaveChangesAsync(cancellationToken).ConfigureAwait(false) > 0;
        if (updated)
        {
            dataObject = this.Map(entity);
            await this.StateProvider.UpdatedAsync(dataObject, cancellationToken).ConfigureAwait(false);
            foreach (var receiver in this.Receivers)
            {
                await receiver.UpdatedAsync(dataObject, cancellationToken).ConfigureAwait(false);
            }
        }

        return updated;
    }
}
