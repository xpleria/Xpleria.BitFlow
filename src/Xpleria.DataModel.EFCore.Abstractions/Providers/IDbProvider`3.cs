// -------------------------------------------------------------------------------
// <copyright file="IDbProvider`3.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.EFCore.Providers
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Xpleria.DataModel;
    using Xpleria.DataModel.Providers;

    /// <summary>
    /// A generic interface for all data providers.
    /// </summary>
    /// <typeparam name="TKey">The type of key used by the model.</typeparam>
    /// <typeparam name="TDataType">The type of data managed by the provider.</typeparam>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    public interface IDbProvider<TKey, TDataType, TEntity> : IDataProvider<TKey, TDataType>
    {
        /// <summary>
        /// Executes the given query and returns an enumerable of the result.
        /// </summary>
        /// <param name="query">An action that executes the query.</param>
        /// <returns>An <see cref="IEnumerable{TDataType}"/> that contains elements from the
        /// data set that is a result of the executed query.</returns>
        IEnumerable<TDataType> ExecuteQuery(Action<IQueryable<TEntity>> query);

        /// <summary>
        /// Executes the given query and returns an enumerable of the result.
        /// </summary>
        /// <param name="query">A function that executes the query.</param>
        /// <returns>An <see cref="IEnumerable{TDataType}"/> that contains elements from the
        /// data set that is a result of the executed query.</returns>
        IEnumerable<TDataType> ExecuteQuery(Func<IQueryable<TEntity>, IQueryable<TEntity>> query);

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

        /// <summary>
        /// Filters a sequence of values based on a predicate.
        /// </summary>
        /// <param name="predicate">A function to test each element for a condition.</param>
        /// <returns>An <see cref="IEnumerable{TDataType}"/> that contains elements from the input
        /// sequence that satisfy the condition.</returns>
        IEnumerable<TDataType> Where(Func<TEntity, bool> predicate);
    }
}
