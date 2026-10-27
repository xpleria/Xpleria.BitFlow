// -------------------------------------------------------------------------------
// <copyright file="StateProvider`1.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.StateProviders;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

/// <summary>
/// The base class for a state provider.
/// </summary>
/// <typeparam name="TDataType">The type of the model for which the state is managed.</typeparam>
/// <remarks>
/// Initializes a new instance of the <see cref="StateProvider{TDataType}"/> class.
/// </remarks>
/// <param name="logger">The logging service.</param>
public class StateProvider<TDataType>(ILogger<ReadOnlyStateProvider<TDataType>> logger)
    : ReadOnlyStateProvider<TDataType>(logger), IStateProvider<TDataType>
{
    /// <inheritdoc/>
    public virtual Task DeletedAsync(TDataType dataObject, CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <inheritdoc/>
    public virtual Task UpdatedAsync(TDataType dataObject, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
