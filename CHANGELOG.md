# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.2.0] - 2026-12-11

First published release. No earlier version was published, so the "breaking" and
"behavioural" notes below (and the sections under "Unpublished history") compare with earlier,
unpublished code only; they matter if you built against that source.

### ⚠️ Behavioural changes

- **Receivers are notified in the background** (ordered background delivery). Writes queue
  receiver callbacks on the state provider and return without waiting; one worker per state
  provider delivers them in write order outside the gate. A throwing receiver is logged and no
  longer fails the write or skips later receivers, and a receiver may call back into the
  provider without deadlocking. Code that expects receivers to have run when a write returns
  must `await provider.FlushNotificationsAsync()`. `IStateProvider` gains `EnqueueNotification`
  and `FlushNotificationsAsync`; `StateProvider` and the data providers implement
  `IAsyncDisposable` (drain on dispose, `NotificationDrainTimeout`). State providers should be
  singletons. `StateProvider.Dispose` no longer disposes the gate.
- `EntityTable.SaveChangesAsync` now **rethrows** `DbUpdateException` (including
  `DbUpdateConcurrencyException`) after logging it. It previously returned `0`, so a failed
  write looked like "nothing to save" and `DbProvider.AddAsync` replaced the cause with a bare
  `ApplicationException`. Callers that relied on the `0` must catch `DbUpdateException`.
- The default `EntityTable.UpdateHookAsync` now copies the incoming entity's scalar values onto
  the tracked entity (`Entry(tracked).CurrentValues.SetValues(incoming)`). Previously the default
  copied nothing, so `UpdateAsync` with a detached instance saved the old values while reporting
  success — and `DbProvider.UpdateAsync` notified receivers of values that were never stored.
  Overrides of the hook are unaffected.

### ⚠️ BREAKING CHANGES — query API (overload-options refactor)

See `docs/04-data-provider-model/` for the full composition order.

- `QueryOptions<TEntity>.Predicate` is now `Expression<Func<TEntity, bool>>` and runs in the
  database, before `Skip`/`Count`. Lambdas at the call site compile unchanged; a stored
  `Func<TEntity, bool>` must become an expression. Predicates EF Core cannot translate now
  throw instead of silently filtering in memory.
- `QueryOptions<TEntity>` gains `Skip`, `AsNoTracking` (default `false`) and `Query`
  (free-form `IQueryable` composition).
- `IEntityTable`: `AsQueryable`, `GetOneAsync`, `UpdateAsync`, `DeleteAsync` (and the protected
  `DeleteHookAsync`) take `QueryOptions<TEntity>? options` instead of
  `bool includeRelatedEntities`. Migration: `includeRelatedEntities: true` →
  `new QueryOptions<TEntity>(IncludeRelatedEntities: true)`. `AsQueryable(options)` now
  applies every option.
- `IReadOnlyDataProvider`: `ExecuteQueryAsync(Func<IEnumerable<T>, IEnumerable<T>>)` and
  `WhereAsync(Func<T, bool>)` are replaced by
  `ExecuteQueryAsync(DataQueryOptions<TDataType>? options = null, …)`.
  `WhereAsync(p)` → `ExecuteQueryAsync(new DataQueryOptions<T>(Predicate: p))`;
  `ExecuteQueryAsync(q)` → `ExecuteQueryAsync(new DataQueryOptions<T>(Query: q))`.
  `MemoryReadOnlyDataProvider` with no options now returns every item (a `null` query used
  to return nothing).
- `IDbProvider`: `ExecuteQueryAsync(Func<IQueryable<TEntity>, IQueryable<TEntity>>)` and
  `WhereAsync(Func<TEntity, bool>)` are replaced by
  `ExecuteQueryAsync(QueryOptions<TEntity> options, …)` (SQL; also runs the table's get
  hook). `q => q.Where(...)` → `new QueryOptions<TEntity>(Predicate: ...)` or `Query: q => ...`.

### Added

- `Xpleria.BitFlow.SignalR`: SignalR data hubs (`ReadOnlyDataHub`, `DataHub`), a broadcasting
  receiver (`HubBroadcastReceiver`), `AddBitFlowHub` / `MapBitFlowHub`. Implements wire contract v1
  for the npm client `@xpleria/bit-flow`.
- `IOrderedSnapshotSource<T>` (implemented by every data provider): a snapshot sent in step with
  the ordered receiver notifications, so a new hub connection's `InitialList` neither misses nor
  overwrites a concurrent write.
- MIT license (`LICENSE`, `PackageLicenseExpression`); copyright holder Neil Patrao in
  package metadata and source headers.
- `test/Xpleria.BitFlow.IntegrationTests`: Docker (Testcontainers) smoke tests for the
  PostgreSQL, MySQL and SQL Server packages; skipped when Docker is unavailable.
- `tools/gate.sh` / `tools/ci-local.sh`: the local merge gate and pipeline-step runner.
- Package metadata: repository/project URLs, tags, README in every package, embedded
  untracked sources, deterministic CI builds, package validation.
- The `[GenerateGenericArity]` source generator ships as an analyzer in
  `Xpleria.BitFlow.Abstractions`.
- `ITableConfig.SoftDelete` (default interface member, `false`) and the optional `softDelete`
  argument on `TableConfig`. When `true`, `DbProvider.DeleteAsync` marks the entity deleted
  (`IsDeleted`) instead of removing the row. The default keeps the previous hard delete.

### Fixed

- Symbol packages: `SymbolsPackageFormat` typo meant `snupkg` was never applied.
- `AddDbContext` XML docs said transient; the registration is scoped.
- Provider package descriptions ("Conntector", "PostgresSQL").
- `EntityTable.GetAllAsync` with both `QueryOptions.Count` and `QueryOptions.Predicate` returned
  fewer than `Count` matches: the limit was applied before the predicate. The limit now counts
  matching entities.
- `FileDataProvider.DeleteAsync` left the model's folder on disk and returned `false`: the
  model was removed before its folder was located. Files are now removed first.
- `FileDataProvider.TryParseKey` never succeeded for `string` keys.
- `MemoryReadOnlyDataProvider.ExecuteQueryAsync` enumerated a lazy query result after
  releasing the state-provider gate; the result is now materialised inside it.
- `DbProvider`'s data-model `ExecuteQueryAsync` streams when no `Query` is given instead of
  buffering every model first.

### ⚠️ Target frameworks

- Explicit targets are now the LTS releases only: `net6.0;net8.0;net10.0` (was
  `net6.0;net7.0;net8.0;net9.0;net10.0`). Apps on .NET 7 and .NET 9 keep working: NuGet
  gives them the `net6.0` and `net8.0` builds respectively (verified with a consumer
  project). The provider packages stay on `net8.0;net10.0`.

### Changed

- The repository moved from Bitbucket to GitHub (`xpleria/Xpleria.BitFlow`); history rewritten
  to the GitHub no-reply author address. CI is GitHub Actions (`.github/workflows/ci.yml`:
  Linux with Docker smoke tests, Windows, end-to-end with the npm client, inspectcode);
  `release.yml` packs on demand and can publish with nuget.org Trusted Publishing.
  Package repository/project URLs point to GitHub. `bitbucket-pipelines.yml` removed;
  `tools/ci-linux.sh` holds the Linux commands for both CI and `tools/ci-local.sh`.
- Parameter names aligned across the provider hierarchy (StyleCop SA1315):
  `IReadOnlyDataProvider.AddRangeAsync(dataObjects, …)`, `IAddQueueProcessor.EnqueueAdd(dataObject)`,
  `DbProvider.AddAsync/AddRangeAsync/UpdateAsync(dataObject(s), …)`. Only callers that pass
  these arguments by name are affected.

### Build

- Central Package Management (`Directory.Packages.props`); `global.json` pins the .NET 10 SDK band.
- EF Core 6.0.36 / 8.0.34 / 10.0.15 and matching provider patches; StyleCop.Analyzers
  1.3.180 (stable, was 1.2 beta); NetAnalyzers 10.0.404; Microsoft.NET.Test.Sdk 18.12.0,
  xunit 2.9.3, xunit.runner.visualstudio 3.1.5, Shouldly 4.3.0.
- Dropped direct references that only pinned transitive versions and are no longer needed
  (`System.Drawing.Common`, `Npgsql`, `Microsoft.Data.SqlClient`, `Azure.Identity`,
  `Microsoft.Identity.Client`, `System.IdentityModel.Tokens.Jwt`); the vulnerability scan is
  clean without them. `SQLitePCLRaw.bundle_e_sqlite3` stays (net6.0: GHSA-2m69-gcr7-jv3q).
- `Directory.Build.*` and every `Xpleria.BitFlow.*.csproj` renamed to their canonical casing, so
  the solution builds on case-sensitive filesystems.
- `Microsoft.Data.SqlClient` 6.1.8 on net10.0 (transitive `System.Security.Cryptography.Pkcs`
  9.0.21; clears GHSA-846f-f764-76mx and GHSA-2fmv-rv2c-59x7).
- Pipeline moved to the .NET 10 SDK image; tests run on every target runtime.

## Unpublished history

Internal development before the first release; nothing below was published.

### Internal 0.2.0 work (until 2026-09-30)

#### ⚠️ BREAKING CHANGES

This release converts the entire library to a fully asynchronous, `Task`-/`ValueTask`-/`IAsyncEnumerable`-based API.
**All public interface method signatures have changed.** Consumers must update their code to use the new async methods.

#### Signature Changes

| Old Method | New Method |
|------------|------------|
| `Add(T)` | `AddAsync(T, CancellationToken)` |
| `AddRange(IEnumerable<T>)` | `AddRangeAsync(IEnumerable<T>, CancellationToken)` |
| `Delete(TKey, bool, bool)` | `DeleteAsync(TKey, bool softDelete = true, bool includeRelatedEntities = false, CancellationToken)` |
| `GetOne(TKey)` / `GetOne(TKey, bool)` | `GetOneAsync(TKey, bool includeRelatedEntities = false, CancellationToken)` |
| `GetAll(...)` (4 overloads) | `GetAllAsync(QueryOptions?, CancellationToken)` → `IAsyncEnumerable<T>` |
| `GetMultiple(...)` (6 overloads) | **Removed** — use `GetAllAsync(QueryOptions?, CancellationToken)` |
| `ExecuteQueryAsync(Action<IEnumerable<TDataType>>, CancellationToken)` | **Removed** — use `ExecuteQueryAsync(Func<IEnumerable<TDataType>, IEnumerable<TDataType>>, CancellationToken)` |
| `ExecuteQueryAsync(Action<IQueryable<TEntity>>, CancellationToken)` | **Removed** — use `ExecuteQueryAsync(Func<IQueryable<TEntity>, IQueryable<TEntity>>, CancellationToken)` |
| `Update(T)` / `Update(T, bool)` | `UpdateAsync(T, bool includeRelatedEntities = false, CancellationToken)` |
| `SaveChanges()` | `SaveChangesAsync(CancellationToken)` |
| `ExecuteThreadSafe(Action)` / `ExecuteThreadSafe<T>(Func<T>)` | `ExecuteThreadSafeAsync(Func<Task>, CancellationToken)` / `ExecuteThreadSafeAsync<T>(Func<Task<T>>, CancellationToken)` |

#### Interface Changes

- `IDataProvider<TKey, TDataType>`, `IReadOnlyDataProvider<TKey, TDataType>` — all methods now async with `CancellationToken`
- `IDataReceiver<T>`, `IReadOnlyDataReceiver<T>` — callbacks are now `Task`-returning (`AddedAsync`, `DeletedAsync`, `UpdatedAsync`, `AddedRangeAsync`, `InitialListAsync`)
- `IStateProvider`, `IStateProvider<T>` — locking methods are now async with `SemaphoreSlim`
- `IEntityTable<TKey, TEntity>` — all CRUD methods are async; `GetMultiple` overload family collapsed into single `GetAllAsync(QueryOptions?, CancellationToken)`
- `IDbProvider` — mirrors `IDataProvider` changes
- `IFileDataProvider<TKey, TFileDataModel>` — `AddFileAsync`/`DeleteFileAsync`/`UpdateFileAsync` are now `Task`-returning with `CancellationToken`. The file-system calls themselves stay synchronous: `Directory.CreateDirectory`, `File.Move`, `Directory.Exists`, `Directory.Delete` and `File.Exists` have no asynchronous equivalents and are no longer wrapped in `Task.Run`.

#### Parameter Renames

- `excludeRelatedEntities` → `includeRelatedEntities` (logic inverted for clarity)
- `QueryOptions.ExcludeRelatedEntities` → `QueryOptions.IncludeRelatedEntities`

#### Added

- **Global EF Core soft-delete query filter**: `ModelBuilderExtension.ApplySoftDeleteQueryFilter(ModelBuilder)` automatically adds `HasQueryFilter(e => !e.IsDeleted)` for all entities implementing `IEntity`. Call this in your `DbContext.OnModelCreating`.
- `QueryOptions<TEntity>` record in `Xpleria.BitFlow.EFCore.Config` for unified query composition.
- `StateProvider` now uses `SemaphoreSlim` for async-safe locking and implements `IDisposable`.
- `AddQueueProcessor` uses `System.Threading.Channels.Channel<T>` for async queuing and implements `IAsyncDisposable`.
- `AddQueueProcessor.DrainTimeout` — the grace period (default 5 s) allowed for the queue to drain on shutdown before the consumer is aborted.
- Analyzers enabled as errors in library projects: `CA2007` (ConfigureAwait), `CA1849` (async/await), `VSTHRD003`, `VSTHRD103`, `VSTHRD110`.

#### Changed

- All `lock` statements in library code replaced with `SemaphoreSlim` where the critical section contains `await`.
- `StateProvider.ExecuteThreadSafeAsync` is reentrant again. `SemaphoreSlim` is not reentrant, so a nested call made from within the gate on the same logical flow (for example a state-provider override calling back into a gated provider method) would deadlock; a reentrancy guard restores the previous `Monitor` semantics.
- `AddQueueProcessor.Flush()` permanently completes the queue. `EnqueueAdd` after a flush now throws `InvalidOperationException` instead of silently dropping the item.
- `AddQueueProcessor.DisposeAsync` drains buffered items (completes the writer, then awaits the consumer) and aborts the consumer only after the configurable `DrainTimeout` grace period, so in-flight batches are no longer lost while shutdown stays bounded even when a provider ignores cancellation.
- `AddQueueProcessor.SetCancellationToken` links the supplied token to the internal source, so cancelling it promptly aborts a pending read, grace delay or batch write instead of only being noticed between batches.
- `FileDataProvider` file-system calls with no asynchronous equivalent (`Directory.CreateDirectory`, `File.Move`, `Directory.Exists`, `Directory.Delete`) are now called synchronously instead of being wrapped in `Task.Run`, which added a thread-pool hop without making the call non-blocking.
- Receiver notification loops remain sequential (`foreach` + `await`) to preserve ordering guarantees.
- `DataStore` remains synchronous, backed by `ConcurrentDictionary` — no async overhead for pure in-memory operations.
- Source generators updated with required `using` statements for compilation.

#### Fixed

- Source generator compilation errors (missing `using System.Collections.Generic`, `System.Linq`, `System`).
- `AddQueueProcessor.CompleteAsync` signature and implementation.
- `DbProvider.ExecuteQueryAsync` `Func` overload returns `IAsyncEnumerable`; the unusable `Action` overload has been removed (see Signature Changes).
- `EntityTable.DeleteAsync` now reuses the single `DbContext` it resolved instead of resolving the context a second time, which could load the entity from one context and remove it through another.
- Removed the dead private `EntityTable.Query` helper.
- `AddQueueProcessor` no longer leaves a pre-loop fault unobserved: the consumer loop is wrapped so a failure is logged rather than surfacing only at disposal.
- Added regression tests covering gate reentrancy, `Flush` being terminal, dispose-time draining, bounded shutdown when a provider's batch write hangs, `SetCancellationToken` propagation, and the surviving `ExecuteQueryAsync` `Func` overload, plus an `EntityTable` CRUD integration test against SQLite (the playbook's Phase D gate).

#### Migration Guide

1. **Update all calls** to use the new `Async` suffix methods with `await`.
2. **Add `CancellationToken`** parameters where required (default `CancellationToken.None` for fire-and-forget).
3. **Replace `GetMultiple` calls** with `GetAllAsync(new QueryOptions { ... }, ct)`.
4. **Call `ModelBuilderExtension.ApplySoftDeleteQueryFilter(modelBuilder)`** in your `DbContext.OnModelCreating` to enable automatic soft-delete filtering.
5. **Update receiver implementations** to return `Task` from `AddedAsync`/`DeletedAsync`/`UpdatedAsync`/`AddedRangeAsync`/`InitialListAsync`.
6. **Replace `StateProvider.ExecuteThreadSafe`** calls with `ExecuteThreadSafeAsync`.
7. **Remove any `.Result`/`.Wait()`/`.GetAwaiter().GetResult()`** — the analyzer will now flag these as errors.
8. **Replace `ExecuteQueryAsync(Action<...>)` calls** with the remaining `Func<...>` overloads — the `Action` overloads could not express a query and have been removed.

### Internal 0.1.0 work (2024)

#### Added

- Initial release of Xpleria.BitFlow reactive data flow library
- In-memory providers, EF Core providers, entity tables, DI extensions
- SignalR integration for real-time updates
- TypeScript client