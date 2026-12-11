// -------------------------------------------------------------------------------
// <copyright file="IReadOnlyStateProvider`1.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.StateProviders;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// The base interface for a state provider.
/// </summary>
/// <typeparam name="TDataType">The data type for which the state is managed.</typeparam>
public interface IReadOnlyStateProvider<TDataType> : IStateProvider
{
    /// <summary>
    /// A callback method that is called when data was added asynchronously.
    /// </summary>
    /// <param name="dataObject">The data that was added.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when processing is done.</returns>
    Task AddedAsync(TDataType dataObject, CancellationToken cancellationToken = default);

    /// <summary>
    /// A callback method that is called when a list of data was added asynchronously.
    /// </summary>
    /// <param name="dataObjects">The list of data objects that was added.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when processing is done.</returns>
    Task AddedRangeAsync(IList<TDataType> dataObjects, CancellationToken cancellationToken = default);

    /// <summary>
    /// A callback method that is called when the provider establishes connection
    /// or reconnects to the database asynchronously.
    /// </summary>
    /// <param name="dataObjects">The list of data objects present in the database at the time of
    /// the connection.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when processing is done.</returns>
    Task InitialListAsync(IList<TDataType> dataObjects, CancellationToken cancellationToken = default);
}
