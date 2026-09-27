// -------------------------------------------------------------------------------
// <copyright file="TestSupport.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using System;
using System.Collections.Generic;
using System.Linq;
using Lamar;
using Microsoft.EntityFrameworkCore;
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
    public TestReadOnlyStateProvider(IContainer container, ILogger<ReadOnlyStateProvider<TestModel>> logger)
        : base(container, logger)
    {
    }

    public int AddedCount { get; private set; }

    public int AddedRangeCount { get; private set; }

    public override void Added(TestModel dataObject) => this.AddedCount++;

    public override void AddedRange(IList<TestModel> dataObjects) => this.AddedRangeCount += dataObjects.Count;
}

internal sealed class TestReadOnlyReceiver : EmptyReadOnlyDataReceiver<TestModel>
{
    public int AddedCount { get; private set; }

    public int AddedRangeCount { get; private set; }

    public new void Added(TestModel dataObject) => this.AddedCount++;

    public new void AddedRange(IList<TestModel> dataObjects) => this.AddedRangeCount += dataObjects.Count;
}

internal sealed class TestStateProvider : StateProvider<TestModel>
{
    public TestStateProvider(IContainer container, ILogger<ReadOnlyStateProvider<TestModel>> logger)
        : base(container, logger)
    {
    }

    public int AddedCalls { get; private set; }

    public int AddedRangeCalls { get; private set; }

    public int UpdatedCalls { get; private set; }

    public int DeletedCalls { get; private set; }

    public override void Added(TestModel dataObject) => this.AddedCalls++;

    public override void AddedRange(IList<TestModel> dataObjects) => this.AddedRangeCalls += dataObjects.Count;

    public override void Updated(TestModel dataObject) => this.UpdatedCalls++;

    public override void Deleted(TestModel dataObject) => this.DeletedCalls++;
}

internal sealed class TestReceiver : EmptyDataReceiver<TestModel>
{
    public int UpdatedCalls { get; private set; }

    public int DeletedCalls { get; private set; }

    public override void Updated(TestModel dataObject) => this.UpdatedCalls++;

    public override void Deleted(TestModel dataObject) => this.DeletedCalls++;
}

internal sealed class TestMemoryDataProvider : MemoryDataProvider<int, TestModel, TestReceiver, TestDataStore, TestStateProvider>
{
    public TestMemoryDataProvider(IContainer container, ILogger<TestMemoryDataProvider> logger)
        : base(container, logger)
    {
    }

    public TestStateProvider TestStateProvider => (TestStateProvider)this.StateProvider;

    public TestReceiver Receiver => this.Container.GetAllInstances<TestReceiver>().Single();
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
