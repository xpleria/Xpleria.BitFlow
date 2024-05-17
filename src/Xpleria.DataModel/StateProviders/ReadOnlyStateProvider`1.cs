// -------------------------------------------------------------------------------
// <copyright file="ReadOnlyStateProvider`1.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.DataModel.StateProviders;

using Lamar;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;

/// <summary>
/// The base class for a state provider.
/// </summary>
/// <typeparam name="TDataType">The type of the model for which the state is managed.</typeparam>
/// <remarks>
/// Initializes a new instance of the <see cref="ReadOnlyStateProvider{TDataType}"/> class.
/// </remarks>
/// <param name="container">The IoC Container.</param>
/// <param name="logger">The logging service.</param>
public class ReadOnlyStateProvider<TDataType>(IContainer container, ILogger<ReadOnlyStateProvider<TDataType>> logger)
    : StateProvider, IReadOnlyStateProvider<TDataType>
{
    /// <summary>
    /// Gets the IoC container.
    /// </summary>
    protected IContainer Container { get; } = container;

    /// <summary>
    /// Gets the logging service.
    /// </summary>
    protected ILogger Logger { get; } = logger;

    /// <inheritdoc/>
    public virtual void Added(TDataType dataObject)
    {
    }

    /// <inheritdoc/>
    public virtual void AddedRange(IList<TDataType> dataObjects)
    {
    }

    /// <inheritdoc/>
    public virtual void InitialList(IList<TDataType> dataObjects)
    {
    }
}