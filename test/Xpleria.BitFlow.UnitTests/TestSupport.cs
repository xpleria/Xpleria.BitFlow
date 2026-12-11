// -------------------------------------------------------------------------------
// <copyright file="TestSupport.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xpleria.BitFlow.EFCore;
using Xpleria.BitFlow.Providers;
using Xpleria.BitFlow.Receivers;
using Xpleria.BitFlow.StateProviders;
using Xpleria.BitFlow.Stores;

internal enum TestEnum
{
    First,
    Second,
}

internal sealed class TestBaseModel : BaseModel
{
    public TestBaseModel()
    {
    }

    public TestBaseModel(DateTime lastUpdated)
        : base(lastUpdated)
    {
    }
}

internal sealed class TestModel : DataModel<int>
{
    public TestModel(int id)
        : base(id)
    {
    }
}

internal sealed class TestFileModel : FileDataModel<int>
{
    public TestFileModel(int id, string fileName)
        : base(id, fileName)
    {
    }

    public TestFileModel(int id, string fileName, DateTime lastUpdated)
        : base(id, fileName, lastUpdated)
    {
    }
}

internal sealed class TestDataStore : DataStore<int, TestModel>
{
}

internal sealed class TestReadOnlyStateProvider : ReadOnlyStateProvider<TestModel>
{
    public TestReadOnlyStateProvider(ILogger<ReadOnlyStateProvider<TestModel>> logger)
        : base(logger)
    {
    }

    public int AddedCount { get; private set; }

    public int AddedRangeCount { get; private set; }

    public override Task AddedAsync(TestModel dataObject, CancellationToken cancellationToken = default)
    {
        this.AddedCount++;
        return Task.CompletedTask;
    }

    public override Task AddedRangeAsync(IList<TestModel> dataObjects, CancellationToken cancellationToken = default)
    {
        this.AddedRangeCount += dataObjects.Count;
        return Task.CompletedTask;
    }
}

internal sealed class TestReadOnlyReceiver : EmptyReadOnlyDataReceiver<TestModel>
{
    public int AddedCount { get; private set; }

    public int AddedRangeCount { get; private set; }

    public override Task AddedAsync(TestModel dataObject, CancellationToken cancellationToken = default)
    {
        this.AddedCount++;
        return Task.CompletedTask;
    }

    public override Task AddedRangeAsync(IList<TestModel> dataObjects, CancellationToken cancellationToken = default)
    {
        this.AddedRangeCount += dataObjects.Count;
        return Task.CompletedTask;
    }
}

internal sealed class TestStateProvider : StateProvider<TestModel>
{
    public TestStateProvider(ILogger<ReadOnlyStateProvider<TestModel>> logger)
        : base(logger)
    {
    }

    public int AddedCalls { get; private set; }

    public int AddedRangeCalls { get; private set; }

    public int UpdatedCalls { get; private set; }

    public int DeletedCalls { get; private set; }

    public override Task AddedAsync(TestModel dataObject, CancellationToken cancellationToken = default)
    {
        this.AddedCalls++;
        return Task.CompletedTask;
    }

    public override Task AddedRangeAsync(IList<TestModel> dataObjects, CancellationToken cancellationToken = default)
    {
        this.AddedRangeCalls += dataObjects.Count;
        return Task.CompletedTask;
    }

    public override Task UpdatedAsync(TestModel dataObject, CancellationToken cancellationToken = default)
    {
        this.UpdatedCalls++;
        return Task.CompletedTask;
    }

    public override Task DeletedAsync(TestModel dataObject, CancellationToken cancellationToken = default)
    {
        this.DeletedCalls++;
        return Task.CompletedTask;
    }
}

internal sealed class TestReceiver : EmptyDataReceiver<TestModel>
{
    public int UpdatedCalls { get; private set; }

    public int DeletedCalls { get; private set; }

    public override Task UpdatedAsync(TestModel dataObject, CancellationToken cancellationToken = default)
    {
        this.UpdatedCalls++;
        return Task.CompletedTask;
    }

    public override Task DeletedAsync(TestModel dataObject, CancellationToken cancellationToken = default)
    {
        this.DeletedCalls++;
        return Task.CompletedTask;
    }
}

internal sealed class TestMemoryDataProvider : MemoryDataProvider<int, TestModel, TestReceiver, TestDataStore, TestStateProvider>
{
    public TestMemoryDataProvider(IServiceProvider serviceProvider, ILogger<TestMemoryDataProvider> logger)
        : base(serviceProvider, logger)
    {
    }

    public TestStateProvider TestStateProvider => (TestStateProvider)this.StateProvider;

    public TestReceiver Receiver => this.ServiceProvider.GetServices<TestReceiver>().Single();
}

internal sealed class HangingAddProvider : MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>
{
    public HangingAddProvider(IServiceProvider serviceProvider, ILogger<MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>> logger)
        : base(serviceProvider, logger)
    {
    }

    // Never completes and ignores its token: models a provider whose batch write hangs forever.
    public override async Task<int> AddRangeAsync(IEnumerable<TestModel> dataObjects, CancellationToken cancellationToken = default)
    {
        await Task.Delay(Timeout.Infinite);
        return 0;
    }
}

internal sealed class TokenHonoringHangingProvider : MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>
{
    public TokenHonoringHangingProvider(IServiceProvider serviceProvider, ILogger<MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>> logger)
        : base(serviceProvider, logger)
    {
    }

    // Blocks until its token is cancelled: models a provider that only stops when cancellation arrives.
    public override async Task<int> AddRangeAsync(IEnumerable<TestModel> dataObjects, CancellationToken cancellationToken = default)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return 0;
    }
}

internal sealed class TestDbContext : DbContext
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseInMemoryDatabase("BitFlowUnitTests");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TestDbEntity>();
        modelBuilder.SetDateTimeKind(DateTimeKind.Utc);
        modelBuilder.SetEnumStringConverter();
    }
}

internal sealed class TestDbEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public TestEnum Status { get; set; } = TestEnum.First;
}
