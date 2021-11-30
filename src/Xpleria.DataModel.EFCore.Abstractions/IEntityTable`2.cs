// -------------------------------------------------------------------------------
// <copyright file="IEntityTable`2.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.EFCore
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Xpleria.DataModel.EFCore.Config;

    /// <summary>
    /// An interface for a table of an entity of the given type.
    /// </summary>
    /// <typeparam name="TKey">The type of key used by the entity.</typeparam>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    public interface IEntityTable<TKey, TEntity>
    {
        /// <summary>
        /// Gets the config for the table.
        /// </summary>
        ITableConfig TableConfig { get; }

        /// <summary>
        /// Adds an entity to the database.
        /// </summary>
        /// <param name="entity">The entity object to be added.</param>
        /// <returns>The entity table for method chaining.</returns>
        IEntityTable<TKey, TEntity> Add(TEntity entity);

        /// <summary>
        /// Adds a list of entities to the database.
        /// </summary>
        /// <param name="entities">The entity objects to be added.</param>
        /// <returns>The entity table for method chaining.</returns>
        IEntityTable<TKey, TEntity> AddRange(IEnumerable<TEntity> entities);

        /// <summary>
        /// Deletes an entity from the database corresponding to the given ID.
        /// </summary>
        /// <param name="id">The ID of the entity to be deleted from the database.</param>
        /// <param name="softDelete">Whether to only soft delete the entity or remove it from the database entirely.</param>
        /// <returns>The entity table for method chaining.</returns>
        IEntityTable<TKey, TEntity> Delete(TKey id, bool softDelete);

        /// <summary>
        /// Deletes an entity from the database corresponding to the given ID.
        /// </summary>
        /// <param name="id">The ID of the entity to be deleted from the database.</param>
        /// <param name="softDelete">Whether to only soft delete the entity or remove it from the database entirely.</param>
        /// <param name="excludeRelatedEntities">Whether to exclude related entities.</param>
        /// <returns>The entity table for method chaining.</returns>
        IEntityTable<TKey, TEntity> Delete(TKey id, bool softDelete, bool excludeRelatedEntities);

        /// <summary>
        /// Returns the DB Set of the table as queryable.
        /// </summary>
        /// <returns>The DB Set of the table as queryable.</returns>
        IQueryable<TEntity> AsQueryable();

        /// <summary>
        /// Returns the DB Set of the table as queryable.
        /// </summary>
        /// <param name="excludeRelatedEntities">Whether to exclude related entities.</param>
        /// <returns>The DB Set of the table as queryable.</returns>
        IQueryable<TEntity> AsQueryable(bool excludeRelatedEntities);

        /// <summary>
        /// Gets the data entry corresponding to the given ID.
        /// </summary>
        /// <param name="id">The ID of the data entry that is to be fetched.</param>
        /// <returns>Returns the data corresponding to the given ID, null if not found.</returns>
        TEntity? GetOne(TKey id);

        /// <summary>
        /// Gets the data entry corresponding to the given ID.
        /// </summary>
        /// <param name="id">The ID of the data entry that is to be fetched.</param>
        /// <param name="excludeRelatedEntities">Whether to exclude related entities.</param>
        /// <returns>Returns the data corresponding to the given ID, null if not found.</returns>
        TEntity? GetOne(TKey id, bool excludeRelatedEntities);

        /// <summary>
        /// Gets all the data entries that were last updated after the given timestamp.
        /// </summary>
        /// <param name="count">The maximum number of position reports to be fetched.</param>
        /// <param name="lastUpdated">The minimum last updated date time value using which the entities should be fetched.</param>
        /// <returns>Returns the list of data entries that were last updated after the given timestamp.</returns>
        IEnumerable<TEntity> GetMultiple(int count, DateTime? lastUpdated);

        /// <summary>
        /// Gets all the data entries that were last updated after the given timestamp.
        /// </summary>
        /// <param name="count">The maximum number of position reports to be fetched.</param>
        /// <param name="lastUpdated">The minimum last updated date time value using which the entities should be fetched.</param>
        /// <param name="excludeRelatedEntities">Whether to exclude related entities.</param>
        /// <returns>Returns the list of data entries that were last updated after the given timestamp.</returns>
        IEnumerable<TEntity> GetMultiple(int count, DateTime? lastUpdated, bool excludeRelatedEntities);

        /// <summary>
        /// Gets all the data entries corresponding to the start and end timestamps.
        /// </summary>
        /// <param name="startTimestamp">The start timestamp.</param>
        /// <param name="endTimestamp">The end timestamp.</param>
        /// <returns>Returns the list of data entries corresponding to the start and end timestamps.</returns>
        IEnumerable<TEntity> GetMultiple(DateTime? startTimestamp, DateTime? endTimestamp);

        /// <summary>
        /// Gets all the data entries corresponding to the start and end timestamps.
        /// </summary>
        /// <param name="startTimestamp">The start timestamp.</param>
        /// <param name="endTimestamp">The end timestamp.</param>
        /// <param name="excludeRelatedEntities">Whether to exclude related entities.</param>
        /// <returns>Returns the list of data entries corresponding to the start and end timestamps.</returns>
        IEnumerable<TEntity> GetMultiple(DateTime? startTimestamp, DateTime? endTimestamp, bool excludeRelatedEntities);

        /// <summary>
        /// Gets all the data entries filtered using the given predicate and
        /// that were last updated after the given timestamp.
        /// </summary>
        /// <param name="count">The maximum number of position reports to be fetched.</param>
        /// <param name="lastUpdated">The minimum last updated date time value using which the entities should be fetched.</param>
        /// <param name="predicate">A function to test each element for a condition.</param>
        /// <returns>Returns the list of data entries filtered using the given predicate and
        /// that were last updated after the given timestamp.</returns>
        IEnumerable<TEntity> GetMultiple(int count, DateTime? lastUpdated, Func<TEntity, bool> predicate);

        /// <summary>
        /// Gets all the data entries filtered using the given predicate and
        /// that were last updated after the given timestamp.
        /// </summary>
        /// <param name="count">The maximum number of position reports to be fetched.</param>
        /// <param name="lastUpdated">The minimum last updated date time value using which the entities should be fetched.</param>
        /// <param name="predicate">A function to test each element for a condition.</param>
        /// <param name="excludeRelatedEntities">Whether to exclude related entities.</param>
        /// <returns>Returns the list of data entries filtered using the given predicate and
        /// that were last updated after the given timestamp.</returns>
        IEnumerable<TEntity> GetMultiple(int count, DateTime? lastUpdated, Func<TEntity, bool> predicate, bool excludeRelatedEntities);

        /// <summary>
        /// Gets all the data entries filtered using the given predicate and
        /// that were last updated after the given timestamp.
        /// </summary>
        /// <param name="count">The maximum number of position reports to be fetched.</param>
        /// <param name="lastUpdated">The minimum last updated date time value using which the entities should be fetched.</param>
        /// <param name="predicate">A function to test each element for a condition.</param>
        /// <param name="orderBy">A function used to order the results.</param>
        /// <returns>Returns the list of data entries filtered using the given predicate and
        /// that were last updated after the given timestamp.</returns>
        IEnumerable<TEntity> GetMultiple(int count, DateTime? lastUpdated, Func<TEntity, bool> predicate, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy);

        /// <summary>
        /// Gets all the data entries filtered using the given predicate and
        /// that were last updated after the given timestamp.
        /// </summary>
        /// <param name="count">The maximum number of position reports to be fetched.</param>
        /// <param name="lastUpdated">The minimum last updated date time value using which the entities should be fetched.</param>
        /// <param name="predicate">A function to test each element for a condition.</param>
        /// <param name="orderBy">A function used to order the results.</param>
        /// <param name="excludeRelatedEntities">Whether to exclude related entities.</param>
        /// <returns>Returns the list of data entries filtered using the given predicate and
        /// that were last updated after the given timestamp.</returns>
        IEnumerable<TEntity> GetMultiple(int count, DateTime? lastUpdated, Func<TEntity, bool> predicate, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy, bool excludeRelatedEntities);

        /// <summary>
        /// Gets all the data entries from the table.
        /// </summary>
        /// <returns>Returns the list of data entries.</returns>
        IEnumerable<TEntity> GetAll();

        /// <summary>
        /// Gets all the data entries from the tables.
        /// </summary>
        /// <param name="excludeRelatedEntities">Whether to exclude related entities.</param>
        /// <returns>Returns the list of data entries.</returns>
        IEnumerable<TEntity> GetAll(bool excludeRelatedEntities);

        /// <summary>
        /// Gets all the data entries filtered using the given predicate.
        /// </summary>
        /// <param name="predicate">A function to test each element for a condition.</param>
        /// <returns>Returns the list of data entries filtered using the given predicate.</returns>
        IEnumerable<TEntity> GetAll(Func<TEntity, bool> predicate);

        /// <summary>
        /// Gets all the data entries filtered using the given predicate.
        /// </summary>
        /// <param name="predicate">A function to test each element for a condition.</param>
        /// <param name="excludeRelatedEntities">Whether to exclude related entities.</param>
        /// <returns>Returns the list of data entries filtered using the given predicate.</returns>
        IEnumerable<TEntity> GetAll(Func<TEntity, bool> predicate, bool excludeRelatedEntities);

        /// <summary>
        /// Saves the changes to the database.
        /// </summary>
        /// <returns>The number of affected rows.</returns>
        int SaveChanges();

        /// <summary>
        /// Updates the given entity in the database.
        /// </summary>
        /// <param name="dataObject">The data that is to be updated.</param>
        /// <returns>The entity table for method chaining.</returns>
        IEntityTable<TKey, TEntity> Update(TEntity dataObject);

        /// <summary>
        /// Updates the given entity in the database.
        /// </summary>
        /// <param name="dataObject">The data that is to be updated.</param>
        /// <param name="excludeRelatedEntities">Whether to exclude related entities.</param>
        /// <returns>The entity table for method chaining.</returns>
        IEntityTable<TKey, TEntity> Update(TEntity dataObject, bool excludeRelatedEntities);
    }
}