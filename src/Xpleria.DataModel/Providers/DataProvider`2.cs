// -------------------------------------------------------------------------------
// <copyright file="DataProvider`2.cs" company="Xpleria.com">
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
public abstract class DataProvider<TKey, TDataType> : DataProvider<TKey, TDataType, IDataReceiver<TDataType>>, IDataProvider<TKey, TDataType>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DataProvider{TKey, TDataType}"/> class.
    /// </summary>
    /// <param name="container">The IoC Container.</param>
    /// <param name="logger">The logging service.</param>
    protected DataProvider(IContainer container, ILogger<DataProvider<TKey, TDataType>> logger)
        : base(container, logger)
    {
    }
}
