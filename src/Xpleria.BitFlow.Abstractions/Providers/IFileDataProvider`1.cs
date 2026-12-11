// -------------------------------------------------------------------------------
// <copyright file="IFileDataProvider`1.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// A generic interface for a file Provider..
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
public interface IFileDataProvider<TKey>
{
    /// <summary>
    /// Gets the folder path where the files are stored.
    /// </summary>
    string ProviderFolder { get; }

    /// <summary>
    /// Adds a file to the data provider source asynchronously.
    /// </summary>
    /// <param name="filePath">The original path to the file.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Returns the ID of the data model. -1 if operation fails.</returns>
    Task<TKey?> AddFileAsync(string filePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a file and other associated files from the data provider source asynchronously.
    /// </summary>
    /// <param name="id">The ID of the model.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Returns whether the operation was successful.</returns>
    Task<bool> DeleteFileAsync(TKey id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the file of a data model in the data provider source asynchronously.
    /// </summary>
    /// <param name="filePath">The original path to the file.</param>
    /// <param name="id">The ID of the model.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Returns whether the operation was successful.</returns>
    Task<bool> UpdateFileAsync(string filePath, TKey id, CancellationToken cancellationToken = default);
}
