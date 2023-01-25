// -------------------------------------------------------------------------------
// <copyright file="DataProvider`3.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.DataModel.Providers;

using Lamar;
using Microsoft.Extensions.Logging;
using Xpleria.DataModel.Receivers;
using Xpleria.DataModel.StateProviders;

/// <summary>
/// The base class for a provider of a read-only type of data.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
/// <typeparam name="TDataType">The type of data that the provider manages.</typeparam>
/// <typeparam name="TReceiver">The type of the receiver for the data type.</typeparam>
public abstract class DataProvider<TKey, TDataType, TReceiver> : DataProvider<TKey, TDataType, TReceiver, IStateProvider<TDataType>>, IDataProvider<TKey, TDataType>
    where TReceiver : IDataReceiver<TDataType>
{
    private readonly IStateProvider<TDataType> stateProvider = new StateProvider<TDataType>();

    /// <summary>
    /// Initializes a new instance of the <see cref="DataProvider{TKey, TDataType, TReceiver}"/> class.
    /// </summary>
    /// <param name="container">The IoC Container.</param>
    /// <param name="logger">The logging service.</param>
    protected DataProvider(IContainer container, ILogger<DataProvider<TKey, TDataType, TReceiver>> logger)
        : base(container, logger)
    {
    }

    /// <inheritdoc/>
    protected override IStateProvider<TDataType> GetStateProvider() => this.stateProvider;
}
