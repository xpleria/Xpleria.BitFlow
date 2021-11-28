// -------------------------------------------------------------------------------
// <copyright file="IDbProvider`2.cs" company="Xpleria.com">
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
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    public interface IDbProvider<TKey, TEntity> : IDataProvider<TKey, TEntity>
    {
        /// <summary>
        /// Executes the given query and returns an enumerable of the result.
        /// </summary>
        /// <param name="query">An action that executes the query.</param>
        /// <returns>An <see cref="IEnumerable{TDataType}"/> that contains elements from the
        /// data set that is a result of the executed query.</returns>
        IEnumerable<TEntity> ExecuteQuery(Action<IQueryable<TEntity>> query);
    }
}
