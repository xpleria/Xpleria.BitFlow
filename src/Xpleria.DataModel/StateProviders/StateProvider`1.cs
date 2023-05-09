// -------------------------------------------------------------------------------
// <copyright file="StateProvider`1.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.DataModel.StateProviders;

using Lamar;
using Microsoft.Extensions.Logging;
using Xpleria.DataModel;

/// <summary>
/// The base class for a state provider.
/// </summary>
/// <typeparam name="TDataType">The type of the model for which the state is managed.</typeparam>
public class StateProvider<TDataType> : ReadOnlyStateProvider<TDataType>, IStateProvider<TDataType>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StateProvider{TDataType}"/> class.
    /// </summary>
    /// <param name="container">The IoC Container.</param>
    /// <param name="logger">The logging service.</param>
    public StateProvider(IContainer container, ILogger<ReadOnlyStateProvider<TDataType>> logger)
        : base(container, logger)
    {
    }

    /// <inheritdoc/>
    public virtual void Deleted(TDataType dataObject)
    {
    }

    /// <inheritdoc/>
    public virtual void Updated(TDataType dataObject)
    {
    }
}
