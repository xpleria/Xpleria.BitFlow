# 01 — Architecture Overview

Current source layout, verified against the project files and declarations. See [build and versioning](../07-build-and-versioning/00-index.md) for the shared build configuration.

## Solution and project references

`Xpleria.BitFlow.slnx` includes the nine .NET projects under `src/` and the unit test project. The TypeScript source directory is not a solution project. Arrows below mean a `ProjectReference` (the `.csproj` for each named project is under its matching `src/` or `test/` directory):

```text
UnitTests -> Xpleria.BitFlow, Xpleria.BitFlow.EFCore
EFCore.Sqlite / EFCore.MySql / EFCore.PostgreSQL / EFCore.SqlServer -> EFCore
EFCore -> EFCore.Abstractions, Xpleria.BitFlow
EFCore.Abstractions -> Xpleria.BitFlow.Abstractions
Xpleria.BitFlow -> Xpleria.BitFlow.Abstractions
```

Names after the first line are prefixed `Xpleria.BitFlow.` where applicable. `build/common.props` also adds the SourceGenerators project as an analyzer reference, not a runtime assembly reference. `build/common.prod.props` targets core, both abstractions, EFCore and SQLite at `net6.0;net8.0;net10.0`; MySql, PostgreSQL and SqlServer override this to `net8.0;net10.0` in their project files. SourceGenerators targets `netstandard2.0`; UnitTests targets `net8.0;net10.0` in its project file.

## Provider and collaborator map

```text
ReadOnlyDataProvider
├── MemoryReadOnlyDataProvider
│   ├── GenericMemoryDataProvider
│   └── MemoryDataProvider ── FileDataProvider
└── DataProvider ── DbProvider
```

These are the highest-arity handwritten classes in `src/Xpleria.BitFlow/Providers/` and ``src/Xpleria.BitFlow.EFCore/Providers/DbProvider`6.cs``. The memory branches implement `IDataProvider` directly rather than deriving from `DataProvider`. `DbProvider` resolves an `IEntityTable`, implemented by the abstract EF Core `EntityTable` in ``src/Xpleria.BitFlow.EFCore/EntityTable`3.cs``. See [data provider model](../04-data-provider-model/00-index.md) for query behavior.

`ReadOnlyDataProvider` resolves a state provider and receiver collection; `MemoryReadOnlyDataProvider` also resolves a data store. Receiver interfaces and no-op implementations are in `src/Xpleria.BitFlow.Abstractions/Receivers/` and `src/Xpleria.BitFlow/Receivers/`. State-provider interfaces and implementations are in the corresponding `StateProviders/` directories; `StateProvider<T>` derives from `ReadOnlyStateProvider<T>`, which derives from `StateProvider`. `DataStore<TKey,TValue>` is a concurrent dictionary implementing `IDataStore` (``src/Xpleria.BitFlow/Stores/DataStore`2.cs``). `AddQueueProcessor` batches additions using a scoped provider (``src/Xpleria.BitFlow/AddQueueProcessor`4.cs``). See [dependency injection](../03-dependency-injection/00-index.md) and [async flows](../02-async-implementation/00-index.md).

## Generic arity generation

`src/Xpleria.BitFlow.SourceGenerators/GenericArityGenerator.cs` is an incremental Roslyn generator that finds classes marked `GenerateGenericArity`; `WrapperGenerator.cs` emits lower-arity wrapper classes using configured defaults and forwards constructors to the handwritten base. The marker and its parameters are in `src/Xpleria.BitFlow.Abstractions/SourceGeneration/GenerateGenericArityAttribute.cs`. `test/Xpleria.BitFlow.UnitTests/ArityGeneratorCoverageTests.cs` checks the attribute parameter order and generated arities. The wrappers are generated build output, not additional handwritten provider files.
