// -------------------------------------------------------------------------------
// <copyright file="ReadOnlyStateProvider`1.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.StateProviders;

using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// The base class for a state provider.
/// </summary>
/// <typeparam name="TDataType">The type of the model for which the state is managed.</typeparam>
/// <remarks>
/// Initializes a new instance of the <see cref="ReadOnlyStateProvider{TDataType}"/> class.
/// </remarks>
/// <param name="logger">The logging service.</param>
public class ReadOnlyStateProvider<TDataType>(ILogger<ReadOnlyStateProvider<TDataType>> logger)
    : StateProvider, IReadOnlyStateProvider<TDataType>
{
    /// <summary>
    /// Gets the logging service.
    /// </summary>
    protected ILogger Logger { get; } = logger;

    /// <inheritdoc/>
    public virtual Task AddedAsync(TDataType dataObject, CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <inheritdoc/>
    public virtual Task AddedRangeAsync(IList<TDataType> dataObjects, CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <inheritdoc/>
    public virtual Task InitialListAsync(IList<TDataType> dataObjects, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
