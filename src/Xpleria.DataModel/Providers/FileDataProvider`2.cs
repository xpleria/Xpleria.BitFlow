// -------------------------------------------------------------------------------
// <copyright file="FileDataProvider`2.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.DataModel.Providers;

using System;
using System.IO;
using Lamar;
using Microsoft.Extensions.Logging;
using Xpleria.DataModel.Receivers;
using Xpleria.DataModel.StateProviders;

/// <summary>
/// The base class for a provider of a read-only type of data.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
/// <typeparam name="TDataType">The type of data that the provider manages.</typeparam>
public abstract class FileDataProvider<TKey, TDataType> : FileDataProvider<TKey, TDataType, IDataReceiver<TDataType>>, IFileDataProvider<TKey, TDataType>
    where TKey : notnull
    where TDataType : class, IFileDataModel<TKey>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FileDataProvider{TKey, TDataType}"/> class.
    /// </summary>
    /// <param name="container">The IoC Container.</param>
    /// <param name="logger">The logging service.</param>
    /// <param name="providerFolder">The folder path where the files are stored.</param>
    protected FileDataProvider(IContainer container, ILogger<FileDataProvider<TKey, TDataType>> logger, string providerFolder)
        : base(container, logger, providerFolder)
    {
    }
}
