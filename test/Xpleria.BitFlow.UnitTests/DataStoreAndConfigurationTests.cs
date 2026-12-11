// -------------------------------------------------------------------------------
// <copyright file="DataStoreAndConfigurationTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using Shouldly;
using Xpleria.BitFlow.EFCore.Config;
using Xunit;

public class DataStoreAndConfigurationTests
{
    [Fact]
    public void DataStore_ActsLikeConcurrentDictionary()
    {
        var store = new TestDataStore();
        var item = new TestModel(7);

        store.TryAdd(7, item).ShouldBeTrue();
        store.ContainsKey(7).ShouldBeTrue();
        store[7].ShouldBe(item);
        store.Count.ShouldBe(1);
    }

    [Fact]
    public void DatabaseConfig_And_TableConfig_ContainConfiguredValues()
    {
        var config = new DatabaseConfig("Server=localhost;Database=TestDb");
        config.ConnectionString.ShouldBe("Server=localhost;Database=TestDb");

        var tableConfig = new TableConfig(deleteAllowed: true, updateAllowed: false);
        tableConfig.DeleteAllowed.ShouldBeTrue();
        tableConfig.UpdateAllowed.ShouldBeFalse();
    }
}
