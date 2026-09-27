// -------------------------------------------------------------------------------
// <copyright file="ProviderAndStateTests.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using System.Collections.Generic;
using System.Linq;
using Lamar;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using Xpleria.BitFlow.Providers;
using Xpleria.BitFlow.Receivers;
using Xpleria.BitFlow.StateProviders;
using Xunit;

public class ProviderAndStateTests
{
    [Fact]
    public void StateProvider_ExecutesSafely_AndTracksInitialization()
    {
        var container = new Container(_ => { });
        var provider = new TestStateProvider(container, NullLogger<ReadOnlyStateProvider<TestModel>>.Instance);
        var sawLock = false;

        provider.ExecuteThreadSafe(() => sawLock = true);
        provider.Init(() => sawLock = true);

        sawLock.ShouldBeTrue();
        provider.StateVariablesInitialized.ShouldBeTrue();
    }

    [Fact]
    public void EmptyReceivers_DoNothing()
    {
        var readOnlyReceiver = new EmptyReadOnlyDataReceiver<TestModel>();
        var receiver = new EmptyDataReceiver<TestModel>();
        var items = new List<TestModel> { new TestModel(1), new TestModel(2) };

        Should.NotThrow(() =>
        {
            readOnlyReceiver.Added(items[0]);
            readOnlyReceiver.AddedRange(items);
            readOnlyReceiver.InitialList(items);
            receiver.Deleted(items[1]);
            receiver.Updated(items[0]);
        });
    }

    [Fact]
    public void MemoryReadOnlyDataProvider_Adds_AndFilters_Data()
    {
        var logger = NullLogger<MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>>.Instance;
        var container = new Container(cfg =>
        {
            cfg.For(typeof(ILogger<>)).Use(typeof(NullLogger<>));
            cfg.For<TestDataStore>().Use<TestDataStore>();
            cfg.For<TestReadOnlyStateProvider>().Use(_ => new TestReadOnlyStateProvider(_.GetInstance<IContainer>(), NullLogger<ReadOnlyStateProvider<TestModel>>.Instance));
            cfg.For<TestReadOnlyReceiver>().Use(_ => new TestReadOnlyReceiver());
        });
        var provider = new MemoryReadOnlyDataProvider<int, TestModel, TestReadOnlyReceiver, TestDataStore, TestReadOnlyStateProvider>(container, logger);

        provider.Add(new TestModel(10));
        provider.Add(new TestModel(20));

        provider.GetAll().Count().ShouldBe(2);
        provider.Where(x => x.Id > 10).Single().Id.ShouldBe(20);
        provider.AddRange(new[] { new TestModel(30), new TestModel(40) }).ShouldBe(2);
        provider.GetAll().Count().ShouldBe(4);
    }

    [Fact]
    public void MemoryDataProvider_UpdateAndDelete_NotifyStateAndReceivers()
    {
        var stateProvider = new TestStateProvider(new Container(_ => { }), NullLogger<ReadOnlyStateProvider<TestModel>>.Instance);
        var receiver = new TestReceiver();
        var container = new Container(cfg =>
        {
            cfg.For(typeof(ILogger<>)).Use(typeof(NullLogger<>));
            cfg.For<TestDataStore>().Use<TestDataStore>();
            cfg.For<TestStateProvider>().Use(stateProvider);
            cfg.For<TestReceiver>().Use(receiver);
        });

        var provider = new TestMemoryDataProvider(container, NullLogger<TestMemoryDataProvider>.Instance);
        var original = new TestModel(9);

        provider.Add(original);
        provider.Update(new TestModel(9));
        provider.Delete(9);

        provider.GetOne(9).ShouldBeNull();
        provider.TestStateProvider.UpdatedCalls.ShouldBe(1);
        provider.TestStateProvider.DeletedCalls.ShouldBe(1);
        provider.TestStateProvider.AddedCalls.ShouldBe(1);
        provider.TestStateProvider.AddedRangeCalls.ShouldBe(0);
        provider.Receiver.UpdatedCalls.ShouldBe(1);
        provider.Receiver.DeletedCalls.ShouldBe(1);
    }
}
