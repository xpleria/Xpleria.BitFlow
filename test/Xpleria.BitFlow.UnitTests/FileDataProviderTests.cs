// -------------------------------------------------------------------------------
// <copyright file="FileDataProviderTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using Xpleria.BitFlow.Providers;
using Xpleria.BitFlow.Receivers;
using Xpleria.BitFlow.StateProviders;
using Xpleria.BitFlow.Stores;
using Xunit;

public sealed class FileDataProviderTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "bitflow-file-tests-" + Guid.NewGuid().ToString("N"));

    private string ProviderFolder => Path.Combine(this.root, "provider");

    public void Dispose()
    {
        if (Directory.Exists(this.root))
        {
            Directory.Delete(this.root, recursive: true);
        }
    }

    [Fact]
    public void Constructor_CreatesProviderFolder()
    {
        var provider = this.CreateProvider<int>(out _);

        Directory.Exists(this.ProviderFolder).ShouldBeTrue();
        provider.ProviderFolder.ShouldBe(this.ProviderFolder);
    }

    [Fact]
    public async Task InitializeFileModelsAsync_RegistersEachModelFoundOnDisk()
    {
        var provider = this.CreateProvider<int>(out var receiver);
        this.WriteModelFolder("alpha");
        this.WriteModelFolder("beta");

        await provider.InitializeFileModelsAsync();

        (await ToListAsync(provider.GetAllAsync())).Count.ShouldBe(2);
        await provider.FlushNotificationsAsync();
        receiver.Added.Count.ShouldBe(2);
    }

    [Fact]
    public async Task InitializeFileModelsAsync_CalledTwice_RegistersModelsOnce()
    {
        var provider = this.CreateProvider<int>(out var receiver);
        this.WriteModelFolder("alpha");

        await provider.InitializeFileModelsAsync();
        await provider.InitializeFileModelsAsync();

        (await ToListAsync(provider.GetAllAsync())).Count.ShouldBe(1);
        await provider.FlushNotificationsAsync();
        receiver.Added.Count.ShouldBe(1);
    }

    [Fact]
    public async Task InitializeFileModelsAsync_SkipsFoldersWhoseModelIsNull()
    {
        var provider = this.CreateProvider<int>(out _);
        this.WriteModelFolder("ignore-me");
        this.WriteModelFolder("keep");

        await provider.InitializeFileModelsAsync();

        var models = await ToListAsync(provider.GetAllAsync());
        models.ShouldHaveSingleItem().FileName.ShouldBe("keep.txt");
    }

    [Fact]
    public async Task InitializeFileModelsAsync_WhenCancelled_Throws()
    {
        var provider = this.CreateProvider<int>(out _);
        this.WriteModelFolder("alpha");
        var cancelled = new CancellationToken(canceled: true);

        await Should.ThrowAsync<OperationCanceledException>(() => provider.InitializeFileModelsAsync(cancelled));
    }

    [Fact]
    public async Task AddFileAsync_MovesFileIntoItsModelFolder_AndReturnsNewKey()
    {
        var provider = this.CreateProvider<int>(out var receiver);
        var source = this.WriteExternalFile("report.txt");

        var key = await provider.AddFileAsync(source);

        key.ShouldBe(1);
        File.Exists(source).ShouldBeFalse();
        File.Exists(Path.Combine(this.ProviderFolder, "report", "report.txt")).ShouldBeTrue();
        (await provider.GetOneAsync(1)).FileName.ShouldBe("report.txt");
        await provider.FlushNotificationsAsync();
        receiver.Added.ShouldHaveSingleItem().Id.ShouldBe(1);
    }

    [Fact]
    public async Task AddFileAsync_EachFile_GetsTheNextKey()
    {
        var provider = this.CreateProvider<int>(out _);

        var first = await provider.AddFileAsync(this.WriteExternalFile("one.txt"));
        var second = await provider.AddFileAsync(this.WriteExternalFile("two.txt"));

        first.ShouldBe(1);
        second.ShouldBe(2);
    }

    [Fact]
    public async Task AddFileAsync_WhenSourceIsMissing_ThrowsFileNotFound()
    {
        var provider = this.CreateProvider<int>(out _);
        var source = this.WriteExternalFile("missing.txt");
        File.Delete(source);

        await Should.ThrowAsync<FileNotFoundException>(() => provider.AddFileAsync(source));
    }

    [Fact]
    public async Task AddFileAsync_WhenCancelled_Throws()
    {
        var provider = this.CreateProvider<int>(out _);
        var source = this.WriteExternalFile("cancelled.txt");
        var cancelled = new CancellationToken(canceled: true);

        await Should.ThrowAsync<OperationCanceledException>(() => provider.AddFileAsync(source, cancelled));
    }

    [Fact]
    public async Task AddAsync_WhenModelFileIsAlreadyInItsFolder_StoresModelWithoutMovingFile()
    {
        var provider = this.CreateProvider<int>(out var receiver);
        var file = this.WriteModelFolder("delta");

        var key = await provider.AddAsync(new KeyedFileModel<int>(5, "delta.txt"));

        key.ShouldBe(5);
        File.Exists(file).ShouldBeTrue();
        (await provider.GetOneAsync(5)).FileName.ShouldBe("delta.txt");
        await provider.FlushNotificationsAsync();
        receiver.Added.ShouldHaveSingleItem().Id.ShouldBe(5);
    }

    [Fact]
    public async Task AddAsync_WhenModelFileDoesNotExist_ThrowsFileNotFound()
    {
        var provider = this.CreateProvider<int>(out _);
        var fileName = "no-such-file-" + Guid.NewGuid().ToString("N") + ".txt";

        await Should.ThrowAsync<FileNotFoundException>(() => provider.AddAsync(new KeyedFileModel<int>(3, fileName)));
    }

    [Fact]
    public async Task DeleteFileAsync_RemovesModelFolder_AndReturnsTrue()
    {
        var provider = this.CreateProvider<int>(out _);
        var key = await provider.AddFileAsync(this.WriteExternalFile("gone.txt"));
        var folder = Path.Combine(this.ProviderFolder, "gone");
        Directory.Exists(folder).ShouldBeTrue();

        (await provider.DeleteFileAsync(key)).ShouldBeTrue();

        Directory.Exists(folder).ShouldBeFalse();
    }

    [Fact]
    public async Task DeleteFileAsync_UnknownKey_ReturnsFalse()
    {
        var provider = this.CreateProvider<int>(out _);

        (await provider.DeleteFileAsync(42)).ShouldBeFalse();
    }

    [Fact]
    public async Task DeleteFileAsync_WhenFolderWasAlreadyRemoved_ReturnsFalse()
    {
        var provider = this.CreateProvider<int>(out _);
        var key = await provider.AddFileAsync(this.WriteExternalFile("manual.txt"));
        Directory.Delete(Path.Combine(this.ProviderFolder, "manual"), recursive: true);

        (await provider.DeleteFileAsync(key)).ShouldBeFalse();
    }

    [Fact]
    public async Task DeleteAsync_UnknownKey_ReturnsFalse()
    {
        var provider = this.CreateProvider<int>(out var receiver);

        (await provider.DeleteAsync(99)).ShouldBeFalse();
        await provider.FlushNotificationsAsync();
        receiver.Deleted.ShouldBeEmpty();
    }

    [Fact]
    public async Task DeleteAsync_ExistingModel_RemovesModelAndItsFolder()
    {
        var provider = this.CreateProvider<int>(out var receiver);
        var key = await provider.AddFileAsync(this.WriteExternalFile("doomed.txt"));
        var folder = Path.Combine(this.ProviderFolder, "doomed");

        (await provider.DeleteAsync(key)).ShouldBeTrue();

        Directory.Exists(folder).ShouldBeFalse();
        (await provider.GetOneAsync(key)).ShouldBeNull();
        await provider.FlushNotificationsAsync();
        receiver.Deleted.ShouldHaveSingleItem().Id.ShouldBe(key);
    }

    [Fact]
    public async Task UpdateAsync_WithReplacementFile_ReplacesModelFolderAndNotifiesReceiver()
    {
        var provider = this.CreateProvider<int>(out var receiver);
        var key = await provider.AddFileAsync(this.WriteExternalFile("old.txt"));
        var replacement = this.WriteExternalFile("new.txt");

        (await provider.UpdateAsync(new KeyedFileModel<int>(key, replacement))).ShouldBeTrue();

        Directory.Exists(Path.Combine(this.ProviderFolder, "old")).ShouldBeFalse();
        File.Exists(Path.Combine(this.ProviderFolder, "new", "new.txt")).ShouldBeTrue();
        await provider.FlushNotificationsAsync();
        receiver.Updated.ShouldHaveSingleItem().Id.ShouldBe(key);
    }

    [Fact]
    public async Task UpdateAsync_UnknownKey_ReturnsFalse()
    {
        var provider = this.CreateProvider<int>(out var receiver);
        var stray = this.WriteExternalFile("stray.txt");

        (await provider.UpdateAsync(new KeyedFileModel<int>(99, stray))).ShouldBeFalse();
        await provider.FlushNotificationsAsync();
        receiver.Updated.ShouldBeEmpty();
    }

    [Fact]
    public async Task UpdateAsync_WhenCancelled_Throws()
    {
        var provider = this.CreateProvider<int>(out _);
        var cancelled = new CancellationToken(canceled: true);

        await Should.ThrowAsync<OperationCanceledException>(() => provider.UpdateAsync(new KeyedFileModel<int>(1, "x.txt"), cancelled));
    }

    [Fact]
    public async Task UpdateFileAsync_ReplacesFileForExistingKey()
    {
        var provider = this.CreateProvider<int>(out var receiver);
        var key = await provider.AddFileAsync(this.WriteExternalFile("first.txt"));
        var replacement = this.WriteExternalFile("fresh.txt");

        (await provider.UpdateFileAsync(replacement, key)).ShouldBeTrue();

        Directory.Exists(Path.Combine(this.ProviderFolder, "first")).ShouldBeFalse();
        File.Exists(Path.Combine(this.ProviderFolder, "fresh", "fresh.txt")).ShouldBeTrue();
        await provider.FlushNotificationsAsync();
        receiver.Updated.ShouldHaveSingleItem().Id.ShouldBe(key);
    }

    [Fact]
    public async Task UpdateFileAsync_UnknownKey_ReturnsFalse()
    {
        var provider = this.CreateProvider<int>(out _);

        (await provider.UpdateFileAsync(this.WriteExternalFile("orphan.txt"), 77)).ShouldBeFalse();
    }

    [Fact]
    public void GetModelFolder_ForModel_UsesFileNameWithoutExtension()
    {
        var provider = this.CreateProvider<int>(out _);

        provider.FolderOf(new KeyedFileModel<int>(1, "sample.final.txt")).ShouldBe(Path.Combine(this.ProviderFolder, "sample.final"));
        provider.FolderOfFileName("plain.dat").ShouldBe(Path.Combine(this.ProviderFolder, "plain"));
    }

    [Fact]
    public async Task GetModelFolder_ForKey_ReturnsFolderOfStoredModelOrNull()
    {
        var provider = this.CreateProvider<int>(out _);
        var key = await provider.AddFileAsync(this.WriteExternalFile("keyed.txt"));

        provider.FolderOfKey(key).ShouldBe(Path.Combine(this.ProviderFolder, "keyed"));
        provider.FolderOfKey(12345).ShouldBeNull();
    }

    [Fact]
    public void TryParseKey_IntegerText_ReturnsTheParsedKey()
    {
        var provider = this.CreateProvider<int>(out _);

        provider.ParseKey("42", out var id).ShouldBeTrue();
        id.ShouldBe(42);
    }

    [Fact]
    public void TryParseKey_NonIntegerText_ReturnsFalse()
    {
        var provider = this.CreateProvider<int>(out _);

        provider.ParseKey("forty-two", out _).ShouldBeFalse();
    }

    [Fact]
    public void TryParseKey_GuidText_ReturnsTheParsedKey()
    {
        var provider = this.CreateProvider<Guid>(out _);
        var guid = Guid.NewGuid();

        provider.ParseKey(guid.ToString(), out var id).ShouldBeTrue();
        id.ShouldBe(guid);
    }

    [Fact]
    public void TryParseKey_NonGuidText_ReturnsFalse()
    {
        var provider = this.CreateProvider<Guid>(out _);

        provider.ParseKey("not-a-guid", out _).ShouldBeFalse();
    }

    [Fact]
    public void TryParseKey_StringKey_ReturnsTheText()
    {
        var provider = this.CreateProvider<string>(out _);

        provider.ParseKey("alpha", out var id).ShouldBeTrue();
        id.ShouldBe("alpha");
    }

    /// <typeparam name="T">The type parameter T.</typeparam>
    private static async Task<List<T>> ToListAsync<T>(IAsyncEnumerable<T> source)
    {
        var list = new List<T>();
        await foreach (var item in source)
        {
            list.Add(item);
        }

        return list;
    }

    /// <typeparam name="TKey">The type parameter TKey.</typeparam>
    private FileProbe<TKey> CreateProvider<TKey>(out FileReceiver<TKey> receiver)
        where TKey : notnull
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<DataStore<TKey, KeyedFileModel<TKey>>>();
        services.AddSingleton<StateProvider<KeyedFileModel<TKey>>>();
        receiver = new FileReceiver<TKey>();
        services.AddSingleton(receiver);
        return new FileProbe<TKey>(services.BuildServiceProvider(), this.ProviderFolder);
    }

    private string WriteModelFolder(string name)
    {
        var folder = Path.Combine(this.ProviderFolder, name);
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, name + ".txt");
        File.WriteAllText(file, name);
        return file;
    }

    private string WriteExternalFile(string name)
    {
        var path = Path.Combine(this.root, "incoming", name);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, name);
        return path;
    }
}

/// <summary>A file-backed model whose key type is chosen by the test.</summary>
/// <typeparam name="TKey">The type parameter TKey.</typeparam>
internal sealed class KeyedFileModel<TKey> : FileDataModel<TKey>
{
    public KeyedFileModel(TKey id, string fileName)
        : base(id, fileName)
    {
    }

    public KeyedFileModel(TKey id, string fileName, DateTime lastUpdated)
        : base(id, fileName, lastUpdated)
    {
    }
}

/// <summary>Records the notifications the file provider sends to its receivers.</summary>
/// <typeparam name="TKey">The type parameter TKey.</typeparam>
internal sealed class FileReceiver<TKey> : EmptyDataReceiver<KeyedFileModel<TKey>>
{
    public List<KeyedFileModel<TKey>> Added { get; } = [];

    public List<KeyedFileModel<TKey>> Updated { get; } = [];

    public List<KeyedFileModel<TKey>> Deleted { get; } = [];

    public override Task AddedAsync(KeyedFileModel<TKey> dataObject, CancellationToken cancellationToken = default)
    {
        this.Added.Add(dataObject);
        return Task.CompletedTask;
    }

    public override Task UpdatedAsync(KeyedFileModel<TKey> dataObject, CancellationToken cancellationToken = default)
    {
        this.Updated.Add(dataObject);
        return Task.CompletedTask;
    }

    public override Task DeletedAsync(KeyedFileModel<TKey> dataObject, CancellationToken cancellationToken = default)
    {
        this.Deleted.Add(dataObject);
        return Task.CompletedTask;
    }
}

/// <summary>
/// A concrete file provider. It implements the abstract model hooks with simple rules
/// (the file name is the model's file, and names starting with "ignore" produce no model)
/// and exposes the protected helpers so they can be exercised directly.
/// </summary>
/// <typeparam name="TKey">The type parameter TKey.</typeparam>
internal sealed class FileProbe<TKey> : FileDataProvider<TKey, KeyedFileModel<TKey>, FileReceiver<TKey>, DataStore<TKey, KeyedFileModel<TKey>>, StateProvider<KeyedFileModel<TKey>>>
    where TKey : notnull
{
    public FileProbe(IServiceProvider serviceProvider, string providerFolder)
        : base(
            serviceProvider,
            NullLogger<FileDataProvider<TKey, KeyedFileModel<TKey>, FileReceiver<TKey>, DataStore<TKey, KeyedFileModel<TKey>>, StateProvider<KeyedFileModel<TKey>>>>.Instance,
            providerFolder)
    {
    }

    public bool ParseKey(string text, out TKey id)
    {
        var parsed = this.TryParseKey(text, out var key);
        id = key;
        return parsed;
    }

    public string FolderOf(KeyedFileModel<TKey> model) => this.GetModelFolder(model);

    public string FolderOfKey(TKey id) => this.GetModelFolder(id);

    public string FolderOfFileName(string fileName) => this.GetModelFolder(fileName);

    protected override KeyedFileModel<TKey> GetModel(string filePath) => this.GetModel(filePath, default, null);

    protected override KeyedFileModel<TKey> GetModel(string filePath, TKey id) => this.GetModel(filePath, id, null);

    protected override KeyedFileModel<TKey> GetModel(string filePath, TKey id, DateTime? lastUpdated)
    {
        var fileName = Path.GetFileName(filePath);
        if (fileName.StartsWith("ignore", StringComparison.Ordinal))
        {
            return null;
        }

        return lastUpdated is DateTime updated
            ? new KeyedFileModel<TKey>(id, fileName, updated)
            : new KeyedFileModel<TKey>(id, fileName);
    }

    protected override string GetModelFile(string folderPath) => Path.GetFileName(Directory.GetFiles(folderPath)[0]);
}
