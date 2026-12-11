# 03 — Dependency Injection

Current collaborator resolution; historical context is in [Lamar decoupling](../../agent-docs/01-lore/03-lamar-decoupling/00-index.md). See [async flows](../02-async-implementation/00-index.md) for the surrounding operations.

## Provider ownership and resolution

- ``src/Xpleria.BitFlow/Providers/ReadOnlyDataProvider`4.cs`` stores the supplied `IServiceProvider`, resolves required `TStateProvider` and materializes `GetServices<TReceiver>()` into a list during construction. A TODO marks receiver-resolution error handling.
- `MemoryReadOnlyDataProvider` (``src/Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider`5.cs``) uses the inherited provider to resolve required `TDataStore` during construction. `DbProvider` (``src/Xpleria.BitFlow.EFCore/Providers/DbProvider`6.cs``) uses the inherited provider to resolve required `TTable` when its `EntityTable` property is accessed.
- `EntityTable` (``src/Xpleria.BitFlow.EFCore/EntityTable`3.cs``) holds its own provider and resolves required `TDbContext` in `GetDbContext()`. `DataProvider`, `MemoryDataProvider`, `GenericMemoryDataProvider`, and `FileDataProvider` forward the supplied provider to their base constructors; `DbProvider` also forwards it. Their declarations are in `src/Xpleria.BitFlow/Providers/` and `src/Xpleria.BitFlow.EFCore/Providers/`.
- `AddQueueProcessor` retains an `IServiceScopeFactory`, resolves its state provider in an initialization scope, and resolves `TProvider` in an async scope per batch (``src/Xpleria.BitFlow/AddQueueProcessor`4.cs``).

## Registration

The three `AddDbContext` overloads in `src/Xpleria.BitFlow.EFCore/Extensions/ServiceCollectionServiceExtensions.cs` converge on an `AddScoped` factory for `TDbContext`. The factory resolves the selected database config and `IDbSelector` (or generic substitutes), throws `InvalidOperationException` if either is missing, configures a `DbContextOptionsBuilder<TDbContext>` through the selector and calls the supplied factory. Despite XML comments saying transient, the actual registration is **scoped**. The extension does not register the config or selector itself.
