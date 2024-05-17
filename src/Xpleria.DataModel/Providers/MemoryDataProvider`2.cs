// -------------------------------------------------------------------------------
// <copyright file="MemoryDataProvider`2.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.DataModel.Providers;

using Lamar;
using Microsoft.Extensions.Logging;
using Xpleria.DataModel.Receivers;

/// <summary>
/// The base class for a provider of a read-only type of data.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
/// <typeparam name="TDataType">The type of data that the provider manages.</typeparam>
/// <remarks>
/// Initializes a new instance of the <see cref="MemoryDataProvider{TKey, TDataType}"/> class.
/// </remarks>
/// <param name="container">The IoC Container.</param>
/// <param name="logger">The logging service.</param>
public class MemoryDataProvider<TKey, TDataType>(IContainer container, ILogger<MemoryDataProvider<TKey, TDataType>> logger)
    : MemoryDataProvider<TKey, TDataType, IDataReceiver<TDataType>>(container, logger), IDataProvider<TKey, TDataType>
    where TKey : notnull
    where TDataType : class, IDataModel<TKey>
{
}