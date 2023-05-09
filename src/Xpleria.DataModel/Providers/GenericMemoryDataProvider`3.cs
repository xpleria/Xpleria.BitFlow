// -------------------------------------------------------------------------------
// <copyright file="GenericMemoryDataProvider`3.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.DataModel.Providers;

using System;
using Lamar;
using Microsoft.Extensions.Logging;
using Xpleria.DataModel.Receivers;
using Xpleria.DataModel.StateProviders;
using Xpleria.DataModel.Stores;

/// <summary>
/// The base class for a provider of a read-only type of data.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
/// <typeparam name="TDataType">The type of data that the provider manages.</typeparam>
/// <typeparam name="TReceiver">The type of the receiver for the data type.</typeparam>
public class GenericMemoryDataProvider<TKey, TDataType, TReceiver> : GenericMemoryDataProvider<TKey, TDataType, TReceiver, IDataStore<TKey, TDataType>>, IDataProvider<TKey, TDataType>
    where TKey : notnull
    where TReceiver : IDataReceiver<TDataType>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GenericMemoryDataProvider{TKey, TDataType, TReceiver}"/> class.
    /// </summary>
    /// <param name="container">The IoC Container.</param>
    /// <param name="logger">The logging service.</param>
    protected GenericMemoryDataProvider(IContainer container, ILogger<GenericMemoryDataProvider<TKey, TDataType, TReceiver>> logger)
        : base(container, logger)
    {
    }
}
