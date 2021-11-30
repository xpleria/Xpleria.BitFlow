// -------------------------------------------------------------------------------
// <copyright file="IFileDataProvider`1.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.Providers
{
    using System;

    /// <summary>
    /// A generic interface for a file Provider.
    /// </summary>
    /// <typeparam name="TKey">The type of the key of the file data provider.</typeparam>
    public interface IFileDataProvider<TKey>
    {
        /// <summary>
        /// Gets the folder path where the files are stored.
        /// </summary>
        string ProviderFolder { get; }

        /// <summary>
        /// Adds a file to the data provider source.
        /// </summary>
        /// <param name="filePath">The original path to the file.</param>
        /// <returns>Returns the ID of the data model. -1 if operation fails.</returns>
        TKey? AddFile(string filePath);

        /// <summary>
        /// Deletes a file and other associated files from the data provider source.
        /// </summary>
        /// <param name="id">The ID of the model.</param>
        /// <returns>Returns whether the operation was successful.</returns>
        bool DeleteFile(TKey id);

        /// <summary>
        /// Updates the file of a data model in the data provider source.
        /// </summary>
        /// <param name="filePath">The original path to the file.</param>
        /// <param name="id">The ID of the model.</param>
        /// <returns>Returns whether the operation was successful.</returns>
        bool UpdateFile(string filePath, TKey id);
    }
}
