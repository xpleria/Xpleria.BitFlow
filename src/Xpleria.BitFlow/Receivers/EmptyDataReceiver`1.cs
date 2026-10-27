// -------------------------------------------------------------------------------
// <copyright file="EmptyDataReceiver`1.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Receivers;

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// A generic empty receiver.
/// </summary>
/// <typeparam name="TDataType">The type of data managed by the receiver.</typeparam>
public class EmptyDataReceiver<TDataType> : EmptyReadOnlyDataReceiver<TDataType>, IDataReceiver<TDataType>
{
    /// <inheritdoc/>
    public virtual Task DeletedAsync(TDataType dataObject, CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <inheritdoc/>
    public virtual Task UpdatedAsync(TDataType dataObject, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
