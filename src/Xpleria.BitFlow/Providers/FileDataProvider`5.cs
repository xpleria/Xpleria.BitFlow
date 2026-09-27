// -------------------------------------------------------------------------------
// <copyright file="FileDataProvider`5.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

using System;
using System.IO;
using Lamar;
using Microsoft.Extensions.Logging;
using Xpleria.BitFlow.Receivers;
using Xpleria.BitFlow.SourceGeneration;
using Xpleria.BitFlow.StateProviders;
using Xpleria.BitFlow.Stores;

/// <summary>
/// The base class for a provider of a read-only type of data.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
/// <typeparam name="TDataType">The type of data that the provider manages.</typeparam>
/// <typeparam name="TReceiver">The type of the receiver for the data type.</typeparam>
/// <typeparam name="TDataStore">The type of the data store.</typeparam>
/// <typeparam name="TStateProvider">The type of the state provider that manages the state for the data type.</typeparam>
[GenerateGenericArity(
    receiver: "global::Xpleria.BitFlow.Receivers.IDataReceiver<TDataType>",
    dataStore: "global::Xpleria.BitFlow.Stores.IDataStore<TKey, TDataType>",
    stateProvider: "global::Xpleria.BitFlow.StateProviders.IStateProvider<TDataType>")]
public abstract class FileDataProvider<TKey, TDataType, TReceiver, TDataStore, TStateProvider> : MemoryDataProvider<TKey, TDataType, TReceiver, TDataStore, TStateProvider>, IFileDataProvider<TKey, TDataType>
    where TKey : notnull
    where TDataType : class, IFileDataModel<TKey>
    where TReceiver : IDataReceiver<TDataType>
    where TDataStore : IDataStore<TKey, TDataType>
    where TStateProvider : IStateProvider<TDataType>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FileDataProvider{TKey, TDataType, TReceiver, TDataStore, TStateProvider}"/> class.
    /// </summary>
    /// <param name="container">The IoC Container.</param>
    /// <param name="logger">The logging service.</param>
    /// <param name="providerFolder">The folder path where the files are stored.</param>
    protected FileDataProvider(IContainer container, ILogger<FileDataProvider<TKey, TDataType, TReceiver, TDataStore, TStateProvider>> logger, string providerFolder)
        : base(container, logger)
    {
        this.ProviderFolder = providerFolder;
        var directoryInfo = Directory.CreateDirectory(providerFolder);
        foreach (var di in directoryInfo.GetDirectories())
        {
            var fileName = this.GetModelFile(di.FullName);
            var filePath = Path.Combine(di.FullName, fileName);
            var model = this.GetModel(filePath);
            if (model is not null)
            {
                this.Add(model);
            }
        }
    }

    /// <summary>
    /// Gets or sets the folder path where the files are stored.
    /// </summary>
    public string ProviderFolder { get; protected set; }

    /// <inheritdoc/>
    public override TKey Add(TDataType dataObject)
    {
        if (!File.Exists(Path.Combine(this.GetModelFolder(dataObject.FileName), dataObject.FileName)))
        {
            return this.StateProvider.ExecuteThreadSafe(() => this.AddFileInternal(dataObject.FileName, dataObject.Id, dataObject.LastUpdated).Id);
        }

        return this.StateProvider.ExecuteThreadSafe(() => this.AddInternal(dataObject));
    }

    /// <summary>
    /// Adds a file to the data provider source.
    /// </summary>
    /// <param name="filePath">The original path to the file.</param>
    /// <returns>Returns the ID of the data model. -1 if operation fails.</returns>
    public TKey? AddFile(string filePath)
    {
        return this.StateProvider.ExecuteThreadSafe(() =>
        {
            var key = this.GetNextId();
            var model = this.AddFileInternal(filePath, key);
            return model == null ? default : this.AddInternal(model);
        });
    }

    /// <inheritdoc/>
    public override bool Delete(TKey id)
    {
        return this.StateProvider.ExecuteThreadSafe(() =>
        {
            if (!this.DeleteInternal(id))
            {
                return false;
            }

            this.DeleteFileInternal(id);
            return true;
        });
    }

    /// <summary>
    /// Deletes a file and other associated files from the data provider source.
    /// </summary>
    /// <param name="id">The ID of the model.</param>
    /// <returns>Returns whether the operation was successful.</returns>
    public virtual bool DeleteFile(TKey id) => this.StateProvider.ExecuteThreadSafe(() => this.DeleteFileInternal(id));

    /// <inheritdoc/>
    public override bool Update(TDataType dataObject)
    {
        return this.StateProvider.ExecuteThreadSafe(() =>
        {
            this.UpdateFileInternal(dataObject.FileName, dataObject.Id, dataObject.LastUpdated);
            if (!this.UpdateInternal(dataObject))
            {
                return false;
            }

            return true;
        });
    }

    /// <summary>
    /// Updates the file of a data model in the data provider source.
    /// </summary>
    /// <param name="filePath">The original path to the file.</param>
    /// <param name="id">The ID of the model.</param>
    /// <returns>Returns whether the operation was successful.</returns>
    public bool UpdateFile(string filePath, TKey id)
    {
        return this.StateProvider.ExecuteThreadSafe(() =>
        {
            this.DeleteFileInternal(id);
            return this.Update(this.AddFileInternal(filePath, id));
        });
    }

    /// <summary>
    /// Adds a file to the data provider source.
    /// </summary>
    /// <param name="filePath">The original path to the file.</param>
    /// <param name="id">The ID of the model.</param>
    /// <param name="lastUpdated">The last updated timestamp.</param>
    /// <returns>Returns the model object.</returns>
    protected virtual TDataType AddFileInternal(string filePath, TKey id, DateTime? lastUpdated = null)
    {
        var fileInfo = new FileInfo(filePath);
        var folder = this.GetModelFolder(filePath);
        Directory.CreateDirectory(folder);
        var newFilePath = Path.Combine(folder, fileInfo.Name);
        File.Move(filePath, newFilePath);
        return this.GetModel(newFilePath, id, lastUpdated);
    }

    /// <summary>
    /// Deletes a file and other associated files from the data provider source.
    /// </summary>
    /// <param name="id">The ID of the model.</param>
    /// <returns>Returns whether the operation was successful.</returns>
    protected virtual bool DeleteFileInternal(TKey id)
    {
        var folderPath = this.GetModelFolder(id);
        if (folderPath is null || !Directory.Exists(folderPath))
        {
            return false;
        }

        Directory.Delete(folderPath, recursive: true);
        return true;
    }

    /// <summary>
    /// Gets the model for the given file.
    /// </summary>
    /// <param name="filePath">The path to the file.</param>
    /// <returns>The model for the given file.</returns>
    protected abstract TDataType GetModel(string filePath);

    /// <summary>
    /// Gets the model for the given file.
    /// </summary>
    /// <param name="filePath">The path to the file.</param>
    /// <param name="id">The ID of the model.</param>
    /// <returns>The model for the given file.</returns>
    protected abstract TDataType GetModel(string filePath, TKey? id);

    /// <summary>
    /// Gets the model for the given file.
    /// </summary>
    /// <param name="filePath">The path to the file.</param>
    /// <param name="id">The ID of the model.</param>
    /// <param name="lastUpdated">The last updated timestamp.</param>
    /// <returns>The model for the given file.</returns>
    protected abstract TDataType GetModel(string filePath, TKey? id, DateTime? lastUpdated);

    /// <summary>
    /// Gets the path to the model file, if exists.
    /// </summary>
    /// <param name="folderPath">The path where the model file is to be searched.</param>
    /// <returns>Returns the file name of the model file.</returns>
    protected abstract string GetModelFile(string folderPath);

    /// <summary>
    /// Gets the folder for the given model.
    /// </summary>
    /// <param name="dataObject">The data object.</param>
    /// <returns>The folder for the given model.</returns>
    protected virtual string GetModelFolder(TDataType dataObject) => this.GetModelFolder(dataObject.FileName);

    /// <summary>
    /// Gets the folder for the given model.
    /// </summary>
    /// <param name="id">The id of the data object..</param>
    /// <returns>The folder for the given model.</returns>
    protected virtual string? GetModelFolder(TKey id)
    {
        var dataObject = this.GetAll().FirstOrDefault(m => EqualityComparer<TKey>.Default.Equals(m.Id, id));
        if (dataObject is null)
        {
            return null;
        }

        return this.GetModelFolder(dataObject.FileName);
    }

    /// <summary>
    /// Gets the folder for the given model.
    /// </summary>
    /// <param name="fileName">The name of the file.</param>
    /// <returns>The folder for the given model.</returns>
    protected virtual string GetModelFolder(string fileName) => Path.Combine(this.ProviderFolder, Path.GetFileNameWithoutExtension(fileName));

    /// <summary>
    /// Parses the string and returns the key.
    /// </summary>
    /// <param name="keyString">The key in string format.</param>
    /// <param name="id">The ID that was parsed.</param>
    /// <returns>Returns the key.</returns>
    protected virtual bool TryParseKey(string keyString, out TKey? id)
    {
        id = default;
        switch (id)
        {
            case int:
                if (int.TryParse(keyString, out var intValue))
                {
                    id = (TKey)Convert.ChangeType(intValue, typeof(TKey));
                    return true;
                }

                break;
            case Guid:
                if (Guid.TryParse(keyString, out var guidValue))
                {
                    id = (TKey)Convert.ChangeType(guidValue, typeof(TKey));
                    return true;
                }

                break;
            case string:
                id = (TKey)Convert.ChangeType(keyString, typeof(TKey));
                break;
        }

        return false;
    }

    /// <summary>
    /// Adds a file to the data provider source.
    /// </summary>
    /// <param name="filePath">The original path to the file.</param>
    /// <param name="id">The ID of the model.</param>
    /// <param name="lastUpdated">The last updated timestamp.</param>
    /// <returns>Returns the model object.</returns>
    protected virtual TDataType UpdateFileInternal(string filePath, TKey id, DateTime? lastUpdated = null)
    {
        this.DeleteFile(id);
        return this.AddFileInternal(filePath, id, lastUpdated);
    }
}