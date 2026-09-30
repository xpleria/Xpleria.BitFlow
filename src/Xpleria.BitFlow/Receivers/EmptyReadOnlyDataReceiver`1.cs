// -------------------------------------------------------------------------------
// <copyright file="EmptyReadOnlyDataReceiver`1.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Receivers;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// A generic empty receiver.
/// </summary>
/// <typeparam name="TDataType">The type of data managed by the receiver.</typeparam>
public class EmptyReadOnlyDataReceiver<TDataType> : IReadOnlyDataReceiver<TDataType>
{
    /// <inheritdoc/>
    public virtual Task AddedAsync(TDataType dataObject, CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <inheritdoc/>
    public virtual Task AddedRangeAsync(IList<TDataType> dataObjects, CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <inheritdoc/>
    public virtual Task InitialListAsync(IList<TDataType> dataObjects, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
