# Best practices audit: verdict, findings, and test coverage

> **Status note (2026-12-11):** receiver notification below describes the code before ordered
> background delivery. Receivers are now queued on the state provider and delivered outside the
> gate; see `docs/04-data-provider-model/00-index.md`, "Receiver notifications". The state-provider
> notification and the gate trace are unchanged.

## Audit table

| Check | Verdict | Evidence |
|---|---|---|
| `CancellationToken` propagation end-to-end | **Pass** | Traced in file 2 (provider→gate→receiver) and file 3 (`EntityTable`→`DbProvider`→`StateProvider`→receiver; `AddQueueProcessor` construction→loop→batch write→`SetCancellationToken` link). No hop drops the token in any traced chain. |
| Analyzer enforcement | **Pass** (fixed 2026-10-27) | `build/common.props:19` sets `WarningsAsErrors` to `CA2007;CA1849;VSTHRD003;VSTHRD103;VSTHRD110` for all projects except the test project and the source-generator project. `CHANGELOG.md:52` previously named a *different*, non-existent rule set (`VSTHRD2001`/`VSTHRD2002`); corrected to match the live `.props` file — see "Discrepancies" below. |
| `ConfigureAwait(false)` in library code | **Pass** | Every `await` in `src/Xpleria.BitFlow*` (excluding `test/`) ends in `.ConfigureAwait(false)`; verified by grep plus manual check of every multi-line hit (`src/Xpleria.BitFlow/Providers/*.cs`, `src/Xpleria.BitFlow.EFCore/EntityTable`3.cs:77-80,129-131`, `src/Xpleria.BitFlow.EFCore/Providers/DbProvider`6.cs`). |
| No sync-over-async (`.Result`/`.Wait()`/`.GetAwaiter().GetResult()`) | **Pass** | Repo-wide grep of `src/` for `\.Result\b|\.Wait\(\)|GetAwaiter\(\)\.GetResult\(\)` returned zero hits. |
| No `async void` | **Pass** | Repo-wide grep for `async void` in `src/` returned zero hits. |
| `SemaphoreSlim` usage correctness | **Pass** | `StateProvider.cs:18` (`new SemaphoreSlim(1, 1)`), `WaitAsync(cancellationToken)` (`:46,70`) inside `try`/`finally` that always `Release()`s (`:55-59,76-80`); `AsyncLocal<bool> gateHeld` reentrancy guard (`:19,36-44,65-68`) proven deadlock-free by `AsyncMigrationRegressionTests.StateProvider_NestedExecuteThreadSafe*` (lines 32-59). |
| `Channel<T>` usage correctness | **Pass** | `Channel.CreateUnbounded<TDataType>()` (`AddQueueProcessor`4.cs:36`); writer completed exactly once via `TryComplete()` guarded by `isCompleted` (`:100-109`); reader drains with `WaitToReadAsync`/`TryRead` (`:146-171`); `EnqueueAdd` throws after flush instead of silently dropping (`:112-118`), matching `CHANGELOG.md:58`. |
| `IAsyncEnumerable<T>` + `[EnumeratorCancellation]` | **Pass** | Present on every iterator method that declares a `CancellationToken` parameter: `MemoryReadOnlyDataProvider`5.cs:77,100,110`; `EntityTable`3.cs:100`; `DbProvider`6.cs:66,84,97,122,135`. |
| `IDisposable`/`IAsyncDisposable` correctness and ordering | **Pass** | `StateProvider : IDisposable` disposes the semaphore (`StateProvider.cs:16,25`). `AddQueueProcessor : IAsyncDisposable` — `DisposeAsync` → `DisposeAsyncCore` → `GC.SuppressFinalize` (`:93-97`); disposal order inside `DisposeAsyncCore` is flush → drain-or-abort → null the task → dispose the `CancellationTokenRegistration` → dispose the `CancellationTokenSource` (`:194-216`), registration-before-source is the correct order. |
| Test coverage for async behavior | **Partial — see dedicated section below** | See "Test coverage" section. |

## Q1 — Is there anything still needing conversion to async?

**No remaining sync I/O-adjacent method was found that should be
`Task`/`IAsyncEnumerable`-returning but isn't.** Checked:

- Every public method on `IReadOnlyDataProvider`2`, `IDataProvider`2`,
  `IDataReceiver`1`/`IReadOnlyDataReceiver`1`, `IStateProvider`/`IStateProvider`1`,
  `IEntityTable`2`, `IDbProvider`2`/`3`, `IFileDataProvider`1`/`2` is `Task`,
  `Task<T>`, `ValueTask`, or `IAsyncEnumerable<T>`-returning.
- `DataStore<TKey,TValue>` (`src/Xpleria.BitFlow/Stores/DataStore`2.cs:16`) is
  deliberately synchronous — it derives directly from `ConcurrentDictionary<TKey,
  TValue>` with no I/O, so there is nothing to make async; `CHANGELOG.md:63`
  documents this as an explicit decision and it is correct (wrapping in-memory
  dictionary ops in `Task.Run` would add overhead with no benefit).
- `FileDataProvider<...>`'s four raw file-system calls (`Directory.CreateDirectory`,
  `File.Move`, `Directory.Exists`, `Directory.Delete`) remain synchronous
  (`FileDataProvider`5.cs:186-188,204,209,327-329`). This is the one area the review
  explicitly asked to double check. **The documented rationale still holds**: as of
  the .NET BCL surface used by this repo (net6.0/net8.0/net10.0 multi-target, per
  `build/common.prod.props`), `System.IO.Directory` and `System.IO.File` have no
  async equivalents for `CreateDirectory`/`Move`/`Exists`/`Delete` — only stream I/O
  (`File.OpenRead`/`ReadAllTextAsync` etc., not used here) has async overloads.
  Wrapping a synchronous syscall in `Task.Run` moves the blocking call to a thread-pool
  thread but does not make the underlying syscall non-blocking, and burns a thread-pool
  slot for the duration — `AddFileInternalAsync`'s own comment makes this exact
  argument (`FileDataProvider`5.cs:182-183`). The methods are still `Task`/`Task<bool>`-
  shaped at the public boundary (`AddFileInternalAsync` returns `Task.FromResult(...)`,
  `DeleteFileInternalAsync` returns `Task.FromResult(false/true)`), so callers still
  compose them with `await` and `CancellationToken` correctly — only the *body* is
  synchronous, which is the intended and documented tradeoff.
- Database provider selectors (`SqliteSelector.cs`, `MySqlSelector.cs`,
  `PostgreSqlSelector.cs`, `SqlServerSelector.cs`) are pure `DbContextOptionsBuilder`
  configuration lambdas with no I/O — correctly left synchronous.

## Genuine best-practice gaps found

One item, small and not a correctness bug:

1. **Receiver notification is not off the hot path.** `AddInternalAsync` in
   `MemoryReadOnlyDataProvider`5.cs:134` still carries a live
   `// TODO: Move receiver notification to a separate long running task.` comment
   (repeated at `:163` for `AddRangeInternalAsync`). Receivers run synchronously,
   inside the `StateProvider` gate, on the caller's await chain. This is explicitly
   *not* a bug — it is required for the "do not switch to `Task.WhenAll`" ordering
   guarantee (see file 2/3) — but it does mean a slow or faulting receiver can extend
   the duration for which the gate is held, blocking all other callers of that
   provider. This is a known, flagged tradeoff rather than an oversight; it is listed
   here because the review asked for genuine gaps and this is the one live `TODO` in
   the traced async code.

A second item flagged in an earlier pass of this review — `CHANGELOG.md`'s analyzer
list naming non-existent `VSTHRD2001`/`VSTHRD2002` rule IDs instead of the real
`VSTHRD003`/`VSTHRD110` the `.props` file enforces — was a documentation accuracy
issue, not a code defect, and has since been **fixed** (`CHANGELOG.md` corrected
2026-10-27). See "Discrepancies" below for the record.

No other gaps were found. In particular: no missing `ConfigureAwait`, no dropped
`CancellationToken`, no `async void`, no sync-over-async, no incorrect
`IDisposable`/`IAsyncDisposable` implementation, and no missing
`[EnumeratorCancellation]` were found anywhere in `src/`.

## Discrepancies between `agent-docs/01-lore/` / `CHANGELOG.md` and the live source

| Source document's claim | Live-source reality | Verified at |
|---|---|---|
| `agent-docs/01-lore/02-async-migration/0020-async-migration-progress.md:140`: `EntityTable` hooks are still `protected virtual bool`/`TEntity` (sync) | All five hooks are `protected virtual Task<...>`-returning | `EntityTable`3.cs:203,209,217,223,230` |
| `...0020-async-migration-progress.md:142`: "No EF Core global query filter for soft delete. Zero `HasQueryFilter` hits repo-wide." | `ModelBuilderExtension.ApplySoftDeleteQueryFilter(ModelBuilder)` exists and calls `HasQueryFilter(lambda)` per entity implementing `IEntity` | `src/Xpleria.BitFlow.EFCore/Extensions/ModelBuilderExtension.cs:72-91` |
| `...0020-async-migration-progress.md:144`: `IReadOnlyDataProvider`2.ExecuteQueryAsync` still buffers into `Task<IEnumerable<TDataType>>`, inconsistent with `IDbProvider`3`'s `IAsyncEnumerable` | Live signature is `IAsyncEnumerable<TDataType> ExecuteQueryAsync(Func<IEnumerable<TDataType>, IEnumerable<TDataType>> query, CancellationToken cancellationToken = default)` — already `IAsyncEnumerable`, consistent with `IDbProvider`3` | `IReadOnlyDataProvider`2.cs:43`; `IDbProvider`3.cs:30` |
| `...0020-async-migration-progress.md:150`: "Analyzers not configured. `CA2007`, `CA1849`, and `VSTHRD003`/`103`/`110` appear nowhere." | They are configured, in exactly that rule set, as `WarningsAsErrors` | `build/common.props:19` |
| `...0020-async-migration-progress.md:154`: "no SQLite integration test" and "3 gaps" in Phase D | `SqliteEntityTableTests.cs` exists and exercises full CRUD + cancellation against a real SQLite connection | `test/Xpleria.BitFlow.UnitTests/SqliteEntityTableTests.cs:28-102` |
| `CHANGELOG.md:52` (before the 2026-10-27 fix): analyzers enabled as errors were listed as "`CA2007`, `CA1849`, `VSTHRD2001`, `VSTHRD100`, `VSTHRD103`, `VSTHRD2002`" | Live `.props` sets `CA2007;CA1849;VSTHRD003;VSTHRD103;VSTHRD110` — different IDs; `VSTHRD2001`/`VSTHRD2002` are not real analyzer rule IDs in `Microsoft.VisualStudio.Threading.Analyzers`. **Fixed**: `CHANGELOG.md:52` now lists the real IDs. | `build/common.props:19`; `CHANGELOG.md:52` |

The first five rows confirm `0020-async-migration-progress.md`'s own "Status: superseded" banner is
accurate — its listed gaps are closed. The last row was a genuine inaccuracy in
`CHANGELOG.md` itself (not flagged by the lore doc's superseded-banner, since that
banner only talks about the pending-work doc's own claims) — it is now corrected, not
still open.

## Test coverage for async behavior

**What is covered**, read directly from the test files (not inferred from names):

- `AsyncMigrationRegressionTests.cs`: gate reentrancy for both `ExecuteThreadSafeAsync`
  overloads under a 5-second deadlock timeout (lines 32-59); `AddQueueProcessor` —
  `Flush()` terminality (`EnqueueAdd` throws after flush, line 87) and dispose-time
  draining of buffered items (lines 62-95); the surviving `ExecuteQueryAsync` `Func`
  overload filtering correctly (lines 97-116); bounded shutdown when a provider's
  batch write hangs (lines 118-148); `SetCancellationToken` propagating promptly to a
  pending batch write (lines 150-188).
- `ProviderAndStateTests.cs`: `StateProvider.ExecuteThreadSafeAsync`/`InitAsync` run
  their callback and track `StateVariablesInitialized` (lines 23-43); empty receivers'
  methods are safely no-ops (lines 45-57); `StateProvider`'s generic overload
  propagates a real `await Task.Delay` inside the gate and returns the right value
  (lines 59-80); `MemoryReadOnlyDataProvider` add/filter/add-range round-trips (lines
  82-102); `MemoryDataProvider` update/delete notify both state provider and receiver
  exactly once each (lines 104-131).
- `SqliteEntityTableTests.cs`: full `EntityTable` CRUD round-trip against a real
  (in-memory) SQLite connection including the `IAsyncEnumerable` `GetAllAsync` path
  (lines 30-79); `AddAsync` honors an already-cancelled token and throws
  `OperationCanceledException` (lines 81-102).

**Gaps in async-specific test coverage**:

1. **No test exercises `DbProvider<...>`'s own async flow directly.** `SqliteEntityTableTests.cs`
   tests `EntityTable` directly, not a `DbProvider<...>` subclass — so `DbProvider`'s
   `AddInternalAsync`/`DeleteInternalAsync`/`UpdateInternalAsync` (the StateProvider
   gate + receiver notification sequencing specific to the EF layer, traced in file 3)
   has no direct test coverage analogous to `ProviderAndStateTests.MemoryDataProvider_UpdateAndDelete_NotifyStateAndReceivers`.
2. **No test asserts receiver-notification *ordering*** (the "do not switch to
   `Task.WhenAll`" guarantee). Existing tests assert notification *counts*
   (`UpdatedCalls.ShouldBe(1)` etc., `ProviderAndStateTests.cs:125-130`) but nothing
   registers multiple receivers and asserts they fire in registration order, which is
   the actual property the sequential-`foreach` design is protecting.
3. **No test asserts `ConfigureAwait`/no-sync-over-async at the regression-suite
   level.** Enforcement today is entirely analyzer-based (`build/common.props:19`,
   verified as a real `WarningsAsErrors` entry); there is no runtime/static test in
   `test/` that would independently catch a future regression if the `.props` file
   were ever edited incorrectly (e.g. during an unrelated refactor of
   `common.props`).
4. **`FileDataProvider<...>`'s async surface has no visible unit test file** among the
   eight files in `test/Xpleria.BitFlow.UnitTests/` (`TestSupport.cs`,
   `SqliteEntityTableTests.cs`, `ProviderAndStateTests.cs`,
   `ModelBuilderExtensionTests.cs`, `DataStoreAndConfigurationTests.cs`,
   `BaseModelTests.cs`, `AsyncMigrationRegressionTests.cs`,
   `ArityGeneratorCoverageTests.cs`) — none of these names or their contents exercise
   `AddFileAsync`/`DeleteFileAsync`/`UpdateFileAsync`/`InitializeFileModelsAsync`, so
   the deliberately-sync-body file I/O methods documented in Q1 above are unverified
   by an automated test for their async-shaped public contract (e.g. that
   `AddFileAsync` actually respects cancellation before performing the file move).
