// -------------------------------------------------------------------------------
// <copyright file="FileDataProvider`2.cs" company="Xpleria.com">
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
/// Initializes a new instance of the <see cref="FileDataProvider{TKey, TDataType}"/> class.
/// </remarks>
/// <param name="container">The IoC Container.</param>
/// <param name="logger">The logging service.</param>
/// <param name="providerFolder">The folder path where the files are stored.</param>
public abstract class FileDataProvider<TKey, TDataType>(IContainer container, ILogger<FileDataProvider<TKey, TDataType>> logger, string providerFolder)
    : FileDataProvider<TKey, TDataType, IDataReceiver<TDataType>>(container, logger, providerFolder), IFileDataProvider<TKey, TDataType>
    where TKey : notnull
    where TDataType : class, IFileDataModel<TKey>
{
}