// -------------------------------------------------------------------------------
// <copyright file="DbProvider`6.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.EFCore.Providers
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Lamar;
    using Lamar.IoC;
    using Microsoft.Extensions.Logging;
    using Xpleria.DataModel;
    using Xpleria.DataModel.Providers;
    using Xpleria.DataModel.Receivers;
    using Xpleria.DataModel.StateProviders;

    /// <summary>
    /// The base class for a data provider.
    /// </summary>
    /// <typeparam name="TKey">The type of key used by the model.</typeparam>
    /// <typeparam name="TDataType">The type of the data the provider manages.</typeparam>
    /// <typeparam name="TEntity">The type of the entity the provider manages.</typeparam>
    /// <typeparam name="TReceiver">The type of the receiver for the data type.</typeparam>
    /// <typeparam name="TStateProvider">The type of the state provider that manages the state for the data type.</typeparam>
    /// <typeparam name="TTable">The type of the table class for the entity.</typeparam>
    public abstract class DbProvider<TKey, TDataType, TEntity, TReceiver, TStateProvider, TTable> : DataProvider<TKey, TDataType, TReceiver, TStateProvider>, IDbProvider<TKey, TDataType, TEntity>
        where TEntity : class, IBaseEntity<TKey>
        where TDataType : class, IDataModel<TKey>
        where TTable : IEntityTable<TKey, TEntity>
        where TStateProvider : IStateProvider<TDataType>
        where TReceiver : IDataReceiver<TDataType>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DbProvider{TKey, TDataType, TEntity, TReceiver, TStateProvider, TTable}"/> class.
        /// </summary>
        /// <param name="container">The IoC Container.</param>
        /// <param name="logger">The logging service.</param>
        public DbProvider(IContainer container, ILogger<DbProvider<TKey, TDataType, TEntity, TReceiver, TStateProvider, TTable>> logger)
            : base(container, logger) => this.EntityTable = container.GetInstance<TTable>();

        /// <summary>
        /// Gets the entity table class.
        /// </summary>
        protected TTable EntityTable { get; }

        /// <summary>
        /// Adds the given data to the database. Executes the operation in a lock statement
        /// using <see cref="StateProvider.ExecuteThreadSafe(Action)"/>.
        /// </summary>
        /// <inheritdoc/>
        public override TKey? Add(TDataType model)
        {
            var entity = default(TEntity);
            this.StateProvider.ExecuteThreadSafe(() => entity = this.AddInternal(model));
            return entity is null ? default : entity.Id;
        }

        /// <summary>
        /// Adds the given data to the database. Executes the operation in a lock statement
        /// using <see cref="StateProvider.ExecuteThreadSafe(Action)"/>.
        /// </summary>
        /// <inheritdoc/>
        public override int AddRange(IEnumerable<TDataType> models)
        {
            var affectedRows = 0;
            this.StateProvider.ExecuteThreadSafe(() => affectedRows = this.AddRangeInternal(models));
            return affectedRows;
        }

        /// <summary>
        /// Deletes the data entry from the database corresponding to the given ID. Executes the operation in a lock statement
        /// using <see cref="StateProvider.ExecuteThreadSafe(Action)"/>.
        /// </summary>
        /// <inheritdoc/>
        public override bool Delete(TKey id)
        {
            var deleted = false;
            this.StateProvider.ExecuteThreadSafe(() => deleted = this.DeleteInternal(id));
            return deleted;
        }

        /// <remarks>
        /// Warning: This method enumerates over the DB set, therefore each enumeration
        /// in the query of the action will cause a database hit. Use <see cref="ExecuteQuery(Action{IQueryable{TEntity}})"/>
        /// instead.
        /// </remarks>
        /// <inheritdoc/>
        public override IEnumerable<TDataType> ExecuteQuery(Action<IEnumerable<TDataType>> query)
        {
            if (query is null)
            {
                return Enumerable.Empty<TDataType>();
            }

            var queryable = this.EntityTable.AsQueryable();
            var enumerable = queryable.Select(e => this.Map(e));
            query.Invoke(enumerable);
            return enumerable.ToList();
        }

        /// <inheritdoc/>
        public IEnumerable<TDataType> ExecuteQuery(Action<IQueryable<TEntity>> query)
        {
            if (query is null)
            {
                return Enumerable.Empty<TDataType>();
            }

            var queryable = this.EntityTable.AsQueryable();
            query.Invoke(queryable);
            return queryable.ToList().Select(e => this.Map(e));
        }

        /// <inheritdoc/>
        public IEnumerable<TDataType> ExecuteQuery(Func<IQueryable<TEntity>, IQueryable<TEntity>> query)
        {
            var entities = this.EntityTable.AsQueryable();
            entities = query?.Invoke(entities) ?? entities;
            foreach (var entity in entities)
            {
                yield return this.Map(entity);
            }
        }

        /// <summary>
        /// Gets all existing data entries. Executes the operation in a lock statement
        /// using <see cref="StateProvider.ExecuteThreadSafe(Action)"/>.
        /// </summary>
        /// <inheritdoc/>
        public override IEnumerable<TDataType> GetAll()
        {
            var dataList = Enumerable.Empty<TDataType>();
            this.StateProvider.ExecuteThreadSafe(() => dataList = this.GetAllInternal());
            return dataList;
        }

        /// <summary>
        /// Gets the data entry corresponding to the given ID. Executes the operation in a lock statement
        /// using <see cref="StateProvider.ExecuteThreadSafe(Action)"/>.
        /// </summary>
        /// <inheritdoc/>
        public override TDataType? GetOne(TKey id)
        {
            var dataObject = default(TDataType);
            this.StateProvider.ExecuteThreadSafe(() => dataObject = this.GetOneInternal(id));
            return dataObject;
        }

        /// <summary>
        /// Maps the given entity to the data object.
        /// </summary>
        /// <param name="entity">The entity object to be mapped.</param>
        /// <returns>Returns the mapped data model object.</returns>
        public abstract TDataType Map(TEntity entity);

        /// <summary>
        /// Maps the given data object to the entity.
        /// </summary>
        /// <param name="dataObject">The data object to be mapped.</param>
        /// <returns>Returns the mapped data model object.</returns>
        public abstract TEntity Map(TDataType dataObject);

        /// <summary>
        /// Updates the given data in the database corresponding to the entry given
        /// by the ID in the data object. Executes the operation in a lock statement
        /// using <see cref="StateProvider.ExecuteThreadSafe(Action)"/>.
        /// </summary>
        /// <inheritdoc/>
        public override bool Update(TDataType model)
        {
            var updated = false;
            this.StateProvider.ExecuteThreadSafe(() => updated = this.UpdateInternal(model));
            return updated;
        }

        /// <inheritdoc/>
        public override IEnumerable<TDataType> Where(Func<TDataType, bool> predicate)
        {
            var enumerable = Enumerable.Empty<TDataType>();
            this.StateProvider.ExecuteThreadSafe(() => enumerable = this.GetAllInternal());
            return enumerable;
        }

        /// <inheritdoc/>
        public IEnumerable<TDataType> Where(Func<TEntity, bool> predicate)
        {
            var enumerable = this.EntityTable.AsQueryable().Where(predicate);
            foreach (var entity in enumerable)
            {
                yield return this.Map(entity);
            }
        }

        /// <summary>
        /// Adds the given data to the database. This method does not use <see cref="StateProvider.ExecuteThreadSafe(Action)"/>
        /// and hence can be wrapped in it, when called from a public method. Caution: Do not call a public method when overriding
        /// this method, as it will cause a deadlock.
        /// </summary>
        /// <param name="dataObject">The data to be added to the database.</param>
        /// <returns>Returns the ID of the database entry corresponding
        /// to the data that was added.</returns>
        protected virtual TEntity? AddInternal(TDataType dataObject)
        {
            var entity = this.Map(dataObject);
            if (this.EntityTable.Add(entity).SaveChanges() == 0)
            {
                return null;
            }

            // Related objects could be updated because of database relationships.
            entity = this.EntityTable.GetOne(entity.Id);
            if (entity is null)
            {
                return default;
            }

            dataObject = this.Map(entity);
            foreach (var receiver in this.Receivers)
            {
                receiver.Added(dataObject);
            }

            this.StateProvider.Added(dataObject);

            return entity;
        }

        /// <summary>
        /// Adds the given data to the database. This method does not use <see cref="StateProvider.ExecuteThreadSafe(Action)"/>
        /// and hence can be wrapped in it, when called from a public method. Caution: Do not call a public method when overriding
        /// this method, as it will cause a deadlock.
        /// </summary>
        /// <param name="dataObjects">The data to be added to the database.</param>
        /// <returns>Returns the ID of the database entry corresponding
        /// to the data that was added.</returns>
        protected virtual int AddRangeInternal(IEnumerable<TDataType> dataObjects)
        {
            var affectedRows = this.EntityTable.AddRange(dataObjects.Select(d => this.Map(d))).SaveChanges();
            if (affectedRows > 0)
            {
                var list = dataObjects.ToList();
                this.StateProvider.AddedRange(list);
                foreach (var receiver in this.Receivers)
                {
                    receiver.AddedRange(list);
                }
            }

            return affectedRows;
        }

        /// <summary>
        /// Deletes the data entry from the database corresponding to the given ID. This method does not use <see cref="StateProvider.ExecuteThreadSafe(Action)"/>
        /// and hence can be wrapped in it, when called from a public method. Caution: Do not call a public method when overriding
        /// this method, as it will cause a deadlock.
        /// </summary>
        /// <param name="id">The ID of the data entry that is to be deleted.</param>
        /// <returns>Returns true if the operation was successful, false otherwise.</returns>
        protected virtual bool DeleteInternal(TKey id)
        {
            if (!this.EntityTable.TableConfig.DeleteAllowed)
            {
                return false;
            }

            var entity = this.EntityTable.GetOne(id);
            if (entity is null)
            {
                return false;
            }

            var deletedObject = this.Map(entity);
            var deleted = this.EntityTable.Delete(id, softDelete: false).SaveChanges() > 0;
            if (deleted)
            {
                this.StateProvider.Deleted(deletedObject);
                foreach (var receiver in this.Receivers)
                {
                    receiver.Deleted(deletedObject);
                }
            }

            return deleted;
        }

        /// <summary>
        /// Gets all the data entries. This method does not use <see cref="StateProvider.ExecuteThreadSafe(Action)"/>
        /// and hence can be wrapped in it, when called from a public method. Caution: Do not call a public method when overriding
        /// this method, as it will cause a deadlock.
        /// </summary>
        /// <returns>Returns the list of data entries
        /// empty list if no entries exist.</returns>
        protected virtual IEnumerable<TDataType> GetAllInternal()
        {
#pragma warning disable IDE0022 // Use expression body for methods
            return from entity in this.EntityTable.GetAll().ToList()
                    where entity is not null
                    select this.Map(entity);
#pragma warning restore IDE0022 // Use expression body for methods
        }

        /// <summary>
        /// Gets the data entry corresponding to the given ID. This method does not use <see cref="StateProvider.ExecuteThreadSafe(Action)"/>
        /// and hence can be wrapped in it, when called from a public method. Caution: Do not call a public method when overriding
        /// this method, as it will cause a deadlock.
        /// </summary>
        /// <param name="id">The ID of the data entry that is to be fetched.</param>
        /// <returns>Returns the data corresponding to the given ID, null if not found.</returns>
        protected virtual TDataType? GetOneInternal(TKey id) => this.EntityTable.GetOne(id) is TEntity entity ? this.Map(entity) : default;

        /// <summary>
        /// Updates the given data in the database corresponding to the entry given
        /// by the ID in the data object. This method does not use <see cref="StateProvider.ExecuteThreadSafe(Action)"/>
        /// and hence can be wrapped in it, when called from a public method. Caution: Do not call a public method when overriding
        /// this method, as it will cause a deadlock.
        /// </summary>
        /// <param name="dataObject">The data that is to be updated.</param>
        /// <returns>Returns true if the operation was successful, false otherwise.</returns>
        protected virtual bool UpdateInternal(TDataType dataObject)
        {
            if (!this.EntityTable.TableConfig.UpdateAllowed)
            {
                return false;
            }

            var entity = this.Map(dataObject);
            var updated = this.EntityTable.Update(entity).SaveChanges() > 0;
            if (updated)
            {
                dataObject = this.Map(entity);
                this.StateProvider.Updated(dataObject);
                foreach (var receiver in this.Receivers)
                {
                    receiver.Updated(dataObject); // The entity could contain more updates based on database relations or restrictions
                }
            }

            return updated;
        }
    }
}
