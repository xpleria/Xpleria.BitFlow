// -------------------------------------------------------------------------------
// <copyright file="IStateProvider`1.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.StateProviders;

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// The base interface for a state provider.
/// </summary>
/// <typeparam name="TDataType">The data type for which the state is managed.</typeparam>
public interface IStateProvider<TDataType> : IStateProvider, IReadOnlyStateProvider<TDataType>
{
    /// <summary>
    /// A callback method that is called in the event a data entry is deleted asynchronously.
    /// </summary>
    /// <param name="dataObject">The data that was deleted.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when processing is done.</returns>
    Task DeletedAsync(TDataType dataObject, CancellationToken cancellationToken = default);

    /// <summary>
    /// A callback method that is called when a data entry was updated asynchronously.
    /// </summary>
    /// <param name="dataObject">The data that was updated.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when processing is done.</returns>
    Task UpdatedAsync(TDataType dataObject, CancellationToken cancellationToken = default);
}
