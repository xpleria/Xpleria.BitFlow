// -------------------------------------------------------------------------------
// <copyright file="EntityTable`2.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.EFCore
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Lamar;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.Logging;
    using Xpleria.DataModel;
    using Xpleria.DataModel.EFCore.Config;

    /// <summary>
    /// An abstract class for an entity table.
    /// </summary>
    /// <typeparam name="TKey">The type of key used by the entity.</typeparam>
    /// <typeparam name="TEntity">The type of the entity of the table.</typeparam>
    /// <typeparam name="TDbContext">The concrete type of the database context.</typeparam>
    public abstract class EntityTable<TKey, TEntity, TDbContext> : IEntityTable<TKey, TEntity>
        where TKey : notnull
        where TEntity : class, IEntity<TKey>
        where TDbContext : DbContext
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EntityTable{TKey, TEntity, TDbContext}"/> class.
        /// </summary>
        /// <param name="container">The IoC Container.</param>
        /// <param name="logger">The logging service.</param>
        /// <param name="tableConfig">The config for the table.</param>
        public EntityTable(IContainer container, ILogger logger, ITableConfig tableConfig)
        {
            this.Container = container;
            this.Logger = logger;
            this.TableConfig = tableConfig;
        }

        /// <inheritdoc/>
        public ITableConfig TableConfig { get; }

        /// <summary>
        /// Gets the IoC Container.
        /// </summary>
        protected IContainer Container { get; }

        /// <summary>
        /// Gets the logging service.
        /// </summary>
        protected ILogger Logger { get; }

        /// <inheritdoc/>
        public virtual IEntityTable<TKey, TEntity> Add(TEntity entity)
        {
            var context = this.GetDbContext();

            if (entity != null && this.AddHook(entity))
            {
                context.Add(entity);
            }

            return this;
        }

        /// <inheritdoc/>
        public virtual IEntityTable<TKey, TEntity> AddRange(IEnumerable<TEntity> entities)
        {
            if (entities is null)
            {
                throw new ArgumentNullException(nameof(entities));
            }

            var context = this.GetDbContext();

            var checkedEntites = this.AddRangeHook(entities);

            if (checkedEntites.Any())
            {
                context.AddRange(checkedEntites);
            }

            return this;
        }

        /// <inheritdoc/>
        public virtual IQueryable<TEntity> AsQueryable()
        {
            var context = this.GetDbContext();
            return context.Set<TEntity>().AsQueryable();
        }

        /// <inheritdoc/>
        public virtual IQueryable<TEntity> AsQueryable(bool excludeRelatedEntities = false)
        {
            var dbset = this.GetDbContext().Set<TEntity>();
            return (excludeRelatedEntities ? dbset : this.Include(dbset)).AsQueryable();
        }

        /// <inheritdoc/>
        /// <exception cref="InvalidOperationException">Delete operation is not allowed.</exception>
        public virtual IEntityTable<TKey, TEntity> Delete(TKey id, bool softDelete = true)
        {
            return this.Delete(id, softDelete, false);
        }

        /// <inheritdoc/>
        /// <exception cref="InvalidOperationException">Delete operation is not allowed.</exception>
        public virtual IEntityTable<TKey, TEntity> Delete(TKey id, bool softDelete = true, bool excludeRelatedEntities = false)
        {
            if (!this.TableConfig.DeleteAllowed)
            {
                throw new InvalidOperationException($"Table config does not allow deleting. {this.GetType().Name}");
            }

            var context = this.GetDbContext();

            var dbSet = context.Set<TEntity>();
            var entity = (excludeRelatedEntities ? dbSet : this.Include(dbSet)).SingleOrDefault(e => id.Equals(e.Id) == true);
            if (entity is null || !this.DeleteHook(entity))
            {
                this.Logger.LogError("The entity is either null or the delete hook returned false.");
                return this;
            }

            if (softDelete)
            {
                entity.IsDeleted = true;
            }
            else
            {
                context.Set<TEntity>().Remove(entity);
            }

            return this;
        }

        /// <inheritdoc/>
        public virtual IEnumerable<TEntity> GetAll()
        {
            return this.GetAll(null);
        }

        /// <inheritdoc/>
        public virtual IEnumerable<TEntity> GetAll(bool excludeRelatedEntities = false)
        {
            return this.GetAll(null, excludeRelatedEntities);
        }

        /// <inheritdoc/>
        public virtual IEnumerable<TEntity> GetAll(Func<TEntity, bool>? predicate)
        {
            return this.GetAll(predicate, false);
        }

        /// <inheritdoc/>
        public virtual IEnumerable<TEntity> GetAll(Func<TEntity, bool>? predicate, bool excludeRelatedEntities = false)
        {
            var context = this.GetDbContext();
            var list = Enumerable.Empty<TEntity>();

            if (context is null)
            {
                return Enumerable.Empty<TEntity>();
            }

            var dbSet = context.Set<TEntity>();
            try
            {
                list = (excludeRelatedEntities ? dbSet : this.Include(dbSet)).OrderByDescending(x => x.LastUpdated);
                if (predicate is not null)
                {
                    list = list.Where(predicate);
                }
            }
            catch (ArgumentNullException e)
            {
                this.Logger.LogError(e, $"An exception occured when getting the list of entities from the database. {e.Message}");
            }

            return list.Select(e => this.GetHook(e)).Where(e => e != null);
        }

        /// <inheritdoc/>
        public virtual IEnumerable<TEntity> GetMultiple(int count, DateTime? lastUpdated)
        {
            return this.GetMultiple(count, lastUpdated, null, (queryable) => queryable.OrderByDescending(e => e.LastUpdated));
        }

        /// <inheritdoc/>
        public virtual IEnumerable<TEntity> GetMultiple(int count, DateTime? lastUpdated, bool excludeRelatedEntities = false)
        {
            return this.GetMultiple(count, lastUpdated, null, (queryable) => queryable.OrderByDescending(e => e.LastUpdated), excludeRelatedEntities);
        }

        /// <inheritdoc/>
        public virtual IEnumerable<TEntity> GetMultiple(DateTime? startTimestamp, DateTime? endTimestamp)
        {
            return this.GetMultiple(0, endTimestamp, null, (queryable) => queryable.Where(e => e.LastUpdated < startTimestamp).OrderByDescending(e => e.LastUpdated));
        }

        /// <inheritdoc/>
        public virtual IEnumerable<TEntity> GetMultiple(DateTime? startTimestamp, DateTime? endTimestamp, bool excludeRelatedEntities = false)
        {
            return this.GetMultiple(0, endTimestamp, null, (queryable) => queryable.Where(e => e.LastUpdated < startTimestamp).OrderByDescending(e => e.LastUpdated), excludeRelatedEntities);
        }

        /// <inheritdoc/>
        public virtual IEnumerable<TEntity> GetMultiple(int count, DateTime? lastUpdated, Func<TEntity, bool>? predicate)
        {
            return this.GetMultiple(count, lastUpdated, predicate, (queryable) => queryable.OrderByDescending(e => e.LastUpdated));
        }

        /// <inheritdoc/>
        public virtual IEnumerable<TEntity> GetMultiple(int count, DateTime? lastUpdated, Func<TEntity, bool>? predicate, bool excludeRelatedEntities = false)
        {
            return this.GetMultiple(count, lastUpdated, predicate, (queryable) => queryable.OrderByDescending(e => e.LastUpdated), excludeRelatedEntities);
        }

        /// <inheritdoc/>
        public virtual IEnumerable<TEntity> GetMultiple(int count, DateTime? lastUpdated, Func<TEntity, bool>? predicate, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy)
        {
            return this.GetMultiple(count, lastUpdated, predicate, (queryable) => queryable.OrderByDescending(e => e.LastUpdated), false);
        }

        /// <inheritdoc/>
        public virtual IEnumerable<TEntity> GetMultiple(int count, DateTime? lastUpdated, Func<TEntity, bool>? predicate, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy, bool excludeRelatedEntities = false)
        {
            var context = this.GetDbContext();
            var list = Enumerable.Empty<TEntity>();

            if (context is null)
            {
                return list;
            }

            if (orderBy is null)
            {
                orderBy = (queryable) => queryable.OrderByDescending(e => e.LastUpdated);
            }

            var dbSet = context.Set<TEntity>();
            try
            {
                ;
                list = orderBy((excludeRelatedEntities ? dbSet : this.Include(dbSet)).Where(x => x.LastUpdated > (lastUpdated ?? DateTime.MinValue.ToUniversalTime())));
                if (predicate is not null)
                {
                    list = list.Where(predicate);
                }

                list = count > 0 ? list.Take(count) : list;
            }
            catch (ArgumentNullException e)
            {
                this.Logger.LogError(e, $"An exception occured when getting the list of entities from the database. {e.Message}");
            }

            return list.Select(e => this.GetHook(e)).Where(e => e != null);
        }

        /// <inheritdoc/>
        public virtual TEntity? GetOne(TKey id)
        {
            return this.GetOne(id, false);
        }

        /// <inheritdoc/>
        public virtual TEntity? GetOne(TKey id, bool excludeRelatedEntities = false)
        {
            var context = this.GetDbContext();

            var entity = default(TEntity);
            try
            {
                var dbSet = context.Set<TEntity>();
                entity = (excludeRelatedEntities ? dbSet : this.Include(dbSet)).SingleOrDefault(x => x.Id.Equals(id));
            }
            catch (ArgumentNullException e)
            {
                this.Logger.LogError(e, $"An exception occured when getting the entity with id {id}.");
            }

            return entity is null ? null : this.GetHook(entity);
        }

        /// <inheritdoc/>
        public int SaveChanges()
        {
            var context = this.GetDbContext();

            try
            {
                return context.SaveChanges();
            }
            catch (DbUpdateConcurrencyException e)
            {
                this.Logger.LogError(e, $"An exception occured when saving the database context. {e.Message}");
            }
            catch (DbUpdateException e)
            {
                this.Logger.LogError(e, $"An exception occured when saving the database context. {e.Message}");
            }

            return 0;
        }

        /// <inheritdoc/>
        public virtual IEntityTable<TKey, TEntity> Update(TEntity entity)
        {
            return this.Update(entity, false);
        }

        /// <inheritdoc/>
        public virtual IEntityTable<TKey, TEntity> Update(TEntity entity, bool excludeRelatedEntities = false)
        {
            if (!this.TableConfig.UpdateAllowed)
            {
                throw new InvalidOperationException($"Table config does not allow updating. {this.GetType().Name}");
            }

            if (entity is null)
            {
                this.Logger.LogError("The entity to be updated is null.");
                return this;
            }

            var context = this.GetDbContext();

            var trackedEntity = this.GetOne(entity.Id, excludeRelatedEntities);
            if (trackedEntity is null)
            {
                this.Logger.LogError("The entity to be updated was not found in the database.");
                return this;
            }

            if (!this.UpdateHook(trackedEntity, entity))
            {
                this.Logger.LogError("The update hook returned false.");
                return this;
            }

            context.Update(trackedEntity);

            return this;
        }

        /// <summary>
        /// An empty add hook. Override to implement.
        /// </summary>
        /// <param name="entity">The entity object.</param>
        /// <returns>Whether the operation may proceed.</returns>
        protected virtual bool AddHook(TEntity entity)
        {
            return true;
        }

        /// <summary>
        /// Executes add hook for each entity in the list and returns a list
        /// of entities for which the result was true. Override to change behavior.
        /// </summary>
        /// <param name="entityList">The list of entities.</param>
        /// <returns>Whether the operation may proceed.</returns>
        protected virtual IEnumerable<TEntity> AddRangeHook(IEnumerable<TEntity> entityList)
        {
            return entityList.Where(e => this.AddHook(e));
        }

        /// <summary>
        /// An empty add hook. Override to implement.
        /// </summary>
        /// <param name="entity">The entity object.</param>
        /// <returns>Whether the operation may proceed.</returns>
        protected virtual bool DeleteHook(TEntity entity)
        {
            return true;
        }

        /// <summary>
        /// Gets the context object for the database.
        /// </summary>
        /// <returns>The context object for the database.</returns>
        protected virtual TDbContext GetDbContext() => this.Container.GetInstance<TDbContext>();

        /// <summary>
        /// An empty get hook. Override to implement.
        /// </summary>
        /// <param name="entity">The entity object.</param>
        /// <returns>The entity object to be returned.</returns>
        protected virtual TEntity GetHook(TEntity entity)
        {
            return entity;
        }

        /// <summary>
        /// Override this method to include related entities.
        /// </summary>
        /// <param name="dbSet">The DB Set of the entity.</param>
        /// <returns>The <see cref="IQueryable{T}"/> object of the DB Set.</returns>
        protected virtual IQueryable<TEntity> Include(IQueryable<TEntity> dbSet)
        {
            return dbSet;
        }

        /// <summary>
        /// An empty update hook. Override this method to update the tracked entity
        /// from the data in the new entity.
        /// </summary>
        /// <param name="trackedEntity">Tracked Entity.</param>
        /// <param name="newEntity">New Entity.</param>
        /// <returns>Whether the operation may proceed.</returns>
        protected virtual bool UpdateHook(TEntity trackedEntity, TEntity newEntity)
        {
            return true;
        }
    }
}
