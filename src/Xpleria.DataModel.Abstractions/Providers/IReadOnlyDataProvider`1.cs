// -------------------------------------------------------------------------------
// <copyright file="IReadOnlyDataProvider`1.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.Providers
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A generic interface for a provider that handles read-only data.
    /// </summary>
    /// <typeparam name="TKey">The type of key used by the model.</typeparam>
    /// <typeparam name="TDataType">The type of data managed by the provider.</typeparam>
    public interface IReadOnlyDataProvider<TKey, TDataType>
    {
        /// <summary>
        /// Adds the given data to into the data source and broadcasts it to the receiver
        /// if registered.
        /// </summary>
        /// <param name="dataObject">The data that was received.</param>
        /// <returns>Returns the ID of the database entry corresponding
        /// to the data that was added. In ID is not supported, returns empty string.</returns>
        TKey? Add(TDataType dataObject);

        /// <summary>
        /// Adds the given data to into the data source and broadcasts it to the receiver
        /// if registered.
        /// </summary>
        /// <param name="dataObject">The list of data objects to be added.</param>
        /// <returns>Returns the number of objects that were successfully added.</returns>
        int AddRange(IEnumerable<TDataType> dataObject);

        /// <summary>
        /// Executes the given query and returns an enumerable of the result.
        /// </summary>
        /// <param name="query">An action that executes the query.</param>
        /// <returns>An <see cref="IEnumerable{TDataType}"/> that contains elements from the
        /// data set that is a result of the executed query.</returns>
        IEnumerable<TDataType> ExecuteQuery(Action<IEnumerable<TDataType>> query);

        /// <summary>
        /// Gets all data entries.
        /// </summary>
        /// <returns>Returns the list of all data entries, 
        /// empty list if no entries exist.</returns>
        IEnumerable<TDataType> GetAll();

        /// <summary>
        /// Filters a sequence of values based on a predicate.
        /// </summary>
        /// <param name="predicate">A function to test each element for a condition.</param>
        /// <returns>An <see cref="IEnumerable{TDataType}"/> that contains elements from the input
        /// sequence that satisfy the condition.</returns>
        IEnumerable<TDataType> Where(Func<TDataType, bool> predicate);
    }
}
