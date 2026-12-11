// -------------------------------------------------------------------------------
// <copyright file="FileDataProvider`5.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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
    private bool fileModelsInitialized;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileDataProvider{TKey, TDataType, TReceiver, TDataStore, TStateProvider}"/> class.
    /// </summary>
    /// <param name="serviceProvider">The dependency injection service provider.</param>
    /// <param name="logger">The logging service.</param>
    /// <param name="providerFolder">The folder path where the files are stored.</param>
    /// <remarks>
    /// The provider folder is created eagerly because the folder must exist
    /// before any derived constructor runs. The per-folder model scan is <em>not</em> performed here:
    /// constructors cannot await, so it is deferred to <see cref="InitializeFileModelsAsync"/>, which
    /// the host must call once after construction.
    /// </remarks>
    protected FileDataProvider(IServiceProvider serviceProvider, ILogger<FileDataProvider<TKey, TDataType, TReceiver, TDataStore, TStateProvider>> logger, string providerFolder)
        : base(serviceProvider, logger)
    {
        this.ProviderFolder = providerFolder;
        _ = Directory.CreateDirectory(providerFolder);
    }

    /// <summary>
    /// Gets or sets the folder path where the files are stored.
    /// </summary>
    public string ProviderFolder { get; protected set; }

    /// <summary>
    /// Scans the provider folder and registers every model found on disk.
    /// Must be awaited by the host exactly once after the provider is constructed.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when all models on disk have been registered.</returns>
    public virtual async Task InitializeFileModelsAsync(CancellationToken cancellationToken = default)
    {
        if (this.fileModelsInitialized)
        {
            return;
        }

        this.fileModelsInitialized = true;

        var directoryInfo = new DirectoryInfo(this.ProviderFolder);
        var directories = directoryInfo.EnumerateDirectories().ToList();
        foreach (var di in directories)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var fileName = this.GetModelFile(di.FullName);
            var filePath = Path.Combine(di.FullName, fileName);
            var model = this.GetModel(filePath);
            if (model is not null)
            {
                await this.AddAsync(model, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc/>
    public override async Task<TKey> AddAsync(TDataType dataObject, CancellationToken cancellationToken = default) => await this.StateProvider.ExecuteThreadSafeAsync(
        async () =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!File.Exists(Path.Combine(this.GetModelFolder(dataObject.FileName), dataObject.FileName)))
            {
                await this.AddFileInternalAsync(dataObject.FileName, dataObject.Id, dataObject.LastUpdated, cancellationToken).ConfigureAwait(false);
            }

            return await this.AddInternalAsync(dataObject, cancellationToken).ConfigureAwait(false);
        },
        cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public override async Task<bool> DeleteAsync(TKey id, CancellationToken cancellationToken = default) => await this.StateProvider.ExecuteThreadSafeAsync(
        async () =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            // The model folder is located through the stored model, so the files go first: once
            // DeleteInternalAsync has removed the model, its folder can no longer be found. A missing
            // folder does not block removing the model itself.
            _ = await this.DeleteFileInternalAsync(id, cancellationToken).ConfigureAwait(false);
            return await this.DeleteInternalAsync(id, cancellationToken).ConfigureAwait(false);
        },
        cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public override async Task<bool> UpdateAsync(TDataType dataObject, CancellationToken cancellationToken = default) => await this.StateProvider.ExecuteThreadSafeAsync(
        async () =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            await this.UpdateFileInternalAsync(dataObject.FileName, dataObject.Id, dataObject.LastUpdated, cancellationToken).ConfigureAwait(false);
            return await this.UpdateInternalAsync(dataObject, cancellationToken).ConfigureAwait(false);
        },
        cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public async Task<TKey?> AddFileAsync(string filePath, CancellationToken cancellationToken = default) => await this.StateProvider.ExecuteThreadSafeAsync(
        async () =>
        {
            var key = this.GetNextId();
            var model = await this.AddFileInternalAsync(filePath, key, cancellationToken: cancellationToken).ConfigureAwait(false);
            return model is null ? default : await this.AddInternalAsync(model, cancellationToken).ConfigureAwait(false);
        },
        cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public virtual async Task<bool> DeleteFileAsync(TKey id, CancellationToken cancellationToken = default) => await this.StateProvider.ExecuteThreadSafeAsync(
        async () =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return await this.DeleteFileInternalAsync(id, cancellationToken).ConfigureAwait(false);
        },
        cancellationToken).ConfigureAwait(false);

    /// <summary>
    /// Updates the file of a data model in the data provider source.
    /// </summary>
    /// <param name="filePath">The original path to the file.</param>
    /// <param name="id">The ID of the model.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Returns whether the operation was successful.</returns>
    public async Task<bool> UpdateFileAsync(string filePath, TKey id, CancellationToken cancellationToken = default) => await this.StateProvider.ExecuteThreadSafeAsync(
        async () =>
        {
            await this.DeleteFileInternalAsync(id, cancellationToken).ConfigureAwait(false);
            var model = await this.AddFileInternalAsync(filePath, id, cancellationToken: cancellationToken).ConfigureAwait(false);
            return model is not null && await this.UpdateInternalAsync(model, cancellationToken).ConfigureAwait(false);
        },
        cancellationToken).ConfigureAwait(false);

    /// <summary>
    /// Adds a file to the data provider source.
    /// </summary>
    /// <param name="filePath">The original path to the file.</param>
    /// <param name="id">The ID of the model.</param>
    /// <param name="lastUpdated">The last updated timestamp.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Returns the model object.</returns>
    protected virtual Task<TDataType> AddFileInternalAsync(string filePath, TKey id, DateTime? lastUpdated = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Directory.CreateDirectory / File.Move have no asynchronous equivalents; wrapping them in
        // Task.Run would add a thread-pool hop without making the syscall non-blocking.
        var fileInfo = new FileInfo(filePath);
        var folder = this.GetModelFolder(filePath);
        Directory.CreateDirectory(folder);
        var newFilePath = Path.Combine(folder, fileInfo.Name);
        File.Move(filePath, newFilePath);
        return Task.FromResult(this.GetModel(newFilePath, id, lastUpdated));
    }

    /// <summary>
    /// Deletes a file and other associated files from the data provider source.
    /// </summary>
    /// <param name="id">The ID of the model.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Returns whether the operation was successful.</returns>
    protected virtual Task<bool> DeleteFileInternalAsync(TKey id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Directory.Exists / Directory.Delete have no asynchronous equivalents; see AddFileInternalAsync.
        var folderPath = this.GetModelFolder(id);
        if (folderPath is null || !Directory.Exists(folderPath))
        {
            return Task.FromResult(false);
        }

        Directory.Delete(folderPath, recursive: true);
        return Task.FromResult(true);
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
    /// <remarks>
    /// Reads the in-memory store directly rather than going through <c>GetAllAsync</c>: this method is
    /// called from inside the state provider gate, and re-entering the gate would deadlock.
    /// </remarks>
    protected virtual string? GetModelFolder(TKey id)
    {
        var dataObject = this.DataStore.Values.FirstOrDefault(m => EqualityComparer<TKey>.Default.Equals(m.Id, id));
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

        // Dispatch on the key type, not on the value: default(TKey) is null for string keys,
        // so a pattern match on the value can never select the string branch.
        if (typeof(TKey) == typeof(int))
        {
            if (int.TryParse(keyString, NumberStyles.Integer, CultureInfo.InvariantCulture, out var intValue))
            {
                id = (TKey)(object)intValue;
                return true;
            }
        }
        else if (typeof(TKey) == typeof(Guid))
        {
            if (Guid.TryParse(keyString, out var guidValue))
            {
                id = (TKey)(object)guidValue;
                return true;
            }
        }
        else if (typeof(TKey) == typeof(string))
        {
            id = (TKey)(object)keyString;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Replaces the file backing a data model.
    /// </summary>
    /// <param name="filePath">The original path to the file.</param>
    /// <param name="id">The ID of the model.</param>
    /// <param name="lastUpdated">The last updated timestamp.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Returns the model object.</returns>
    protected virtual async Task<TDataType> UpdateFileInternalAsync(string filePath, TKey id, DateTime? lastUpdated = null, CancellationToken cancellationToken = default)
    {
        await this.DeleteFileInternalAsync(id, cancellationToken).ConfigureAwait(false);

        var fileInfo = new FileInfo(filePath);
        var folder = this.GetModelFolder(filePath);
        Directory.CreateDirectory(folder);
        var newFilePath = Path.Combine(folder, fileInfo.Name);
        File.Move(filePath, newFilePath);
        return this.GetModel(newFilePath, id, lastUpdated);
    }
}
