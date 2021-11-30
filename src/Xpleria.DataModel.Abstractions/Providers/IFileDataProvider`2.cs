// -------------------------------------------------------------------------------
// <copyright file="IFileDataProvider`2.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.Providers
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A generic interface for a file Provider.
    /// </summary>
    /// <typeparam name="TKey">The type of the key of the file data provider.</typeparam>
    /// <typeparam name="TFileDataModel">The type of the file data model of the file data provider.</typeparam>
    public interface IFileDataProvider<TKey, TFileDataModel> : IFileDataProvider<TKey>
    {
        /// <summary>
        /// Gets all data entries.
        /// </summary>
        /// <returns>Returns the list of all data entries,
        /// empty list if no entries exist.</returns>
        IEnumerable<TFileDataModel> GetAll();

        /// <summary>
        /// Filters a sequence of values based on a predicate.
        /// </summary>
        /// <param name="predicate">A function to test each element for a condition.</param>
        /// <returns>An <see cref="IEnumerable{TDataType}"/> that contains elements from the input
        /// sequence that satisfy the condition.</returns>
        IEnumerable<TFileDataModel> Where(Func<TFileDataModel, bool> predicate);

        /// <summary>
        /// Gets the data entry corresponding to the given ID.
        /// </summary>
        /// <param name="id">The ID of the data entry that is to be fetched.</param>
        /// <returns>Returns the data corresponding to the given ID, null if not found.</returns>
        TFileDataModel? GetOne(TKey id);
    }
}
