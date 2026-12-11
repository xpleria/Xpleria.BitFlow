// -------------------------------------------------------------------------------
// <copyright file="IDataProvider`2.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// A generic interface for all data providers.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
/// <typeparam name="TDataType">The type of data managed by the provider.</typeparam>
public interface IDataProvider<TKey, TDataType> : IReadOnlyDataProvider<TKey, TDataType>
{
    /// <summary>
    /// Deletes the data entry asynchronously.
    /// </summary>
    /// <param name="id">The ID of the data entry that is to be deleted.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Returns true if the operation was successful, false otherwise.</returns>
    Task<bool> DeleteAsync(TKey id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the data entry asynchronously.
    /// </summary>
    /// <param name="id">The ID of the data entry that is to be fetched.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Returns the data corresponding to the given ID, null if not found.</returns>
    Task<TDataType?> GetOneAsync(TKey id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the given data asynchronously.
    /// </summary>
    /// <param name="dataObject">The data that is to be updated.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Returns true if the operation was successful, false otherwise.</returns>
    Task<bool> UpdateAsync(TDataType dataObject, CancellationToken cancellationToken = default);
}
