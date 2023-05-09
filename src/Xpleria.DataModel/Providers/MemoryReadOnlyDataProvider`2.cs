// -------------------------------------------------------------------------------
// <copyright file="MemoryReadOnlyDataProvider`2.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.DataModel.Providers;

using System;
using System.Collections.Generic;
using System.Linq;
using Lamar;
using Microsoft.Extensions.Logging;
using Xpleria.DataModel.Receivers;
using Xpleria.DataModel.StateProviders;
using Xpleria.DataModel.Stores;

/// <summary>
/// The base class for a provider of a read-only type of data.
/// </summary>
/// <typeparam name="TKey">The type of key to be used for the data provider.</typeparam>
/// <typeparam name="TDataType">The type of data that the provider manages.</typeparam>
public class MemoryReadOnlyDataProvider<TKey, TDataType> : MemoryReadOnlyDataProvider<TKey, TDataType, IReadOnlyDataReceiver<TDataType>, IDataStore<TKey, TDataType>>, IReadOnlyDataProvider<TKey, TDataType>
    where TKey : notnull
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MemoryReadOnlyDataProvider{TKey, TDataType}"/> class.
    /// </summary>
    /// <param name="container">The IoC Container.</param>
    /// <param name="logger">The logging service.</param>
    protected MemoryReadOnlyDataProvider(IContainer container, ILogger<MemoryReadOnlyDataProvider<TKey, TDataType>> logger)
        : base(container, logger)
    {
    }
}
