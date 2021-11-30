// -------------------------------------------------------------------------------
// <copyright file="IDataProvider`2.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.Providers
{
    using System;

    /// <summary>
    /// A generic interface for all data providers.
    /// </summary>
    /// <typeparam name="TKey">The type of key used by the model.</typeparam>
    /// <typeparam name="TDataType">The type of data managed by the provider.</typeparam>
    public interface IDataProvider<TKey, TDataType> : IReadOnlyDataProvider<TKey, TDataType>
    {
        /// <summary>
        /// Deletes the data entry from the database corresponding to the given ID.
        /// </summary>
        /// <param name="id">The ID of the data entry that is to be deleted.</param>
        /// <returns>Returns true if the operation was successful, false otherwise.</returns>
        bool Delete(TKey id);

        /// <summary>
        /// Gets the data entry corresponding to the given ID.
        /// </summary>
        /// <param name="id">The ID of the data entry that is to be fetched.</param>
        /// <returns>Returns the data corresponding to the given ID, null if not found.</returns>
        TDataType? GetOne(TKey id);

        /// <summary>
        /// Updates the given data in the database corresponding to the entry given
        /// by the ID in the data object.
        /// </summary>
        /// <param name="dataObject">The data that is to be updated.</param>
        /// <returns>Returns true if the operation was successful, false otherwise.</returns>
        bool Update(TDataType dataObject);
    }
}
