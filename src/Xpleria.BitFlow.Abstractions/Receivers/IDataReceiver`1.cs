// -------------------------------------------------------------------------------
// <copyright file="IDataReceiver`1.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Receivers;

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// A generic interface for all data receivers.
/// </summary>
/// <typeparam name="TDataType">The type of data managed by the receiver.</typeparam>
public interface IDataReceiver<TDataType> : IReadOnlyDataReceiver<TDataType>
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
