# Async conventions and scope

This file documents the naming/signature conventions actually used for async members
in Xpleria.BitFlow, each proven by citation against the live source — not aspirational
rules copied from a style guide.

## 1. `Async` suffix on every awaitable public/protected member

Every method that returns `Task`, `Task<T>`, `ValueTask`, `ValueTask<T>`, or
`IAsyncEnumerable<T>` is named with an `Async` suffix. Examples, one per return shape:

- `Task<TKey>`: `IReadOnlyDataProvider<TKey,TDataType>.AddAsync` —
  `src/Xpleria.BitFlow.Abstractions/Providers/IReadOnlyDataProvider`2.cs:27`.
- `Task<bool>`: `IDataProvider<TKey,TDataType>.DeleteAsync` — the concrete override at
  `src/Xpleria.BitFlow/Providers/DataProvider`4.cs:38`.
- `Task` (no return value): `IReadOnlyStateProvider<TDataType>.AddedAsync` —
  `src/Xpleria.BitFlow/StateProviders/ReadOnlyStateProvider`1.cs:38`.
- `IAsyncEnumerable<TDataType>`: `GetAllAsync`/`ExecuteQueryAsync` (`WhereAsync` until Phase 4 of the quality roadmap) —
  `src/Xpleria.BitFlow.Abstractions/Providers/IReadOnlyDataProvider`2.cs:43,50,58`.
- `ValueTask`/`ValueTask<T>`: `AddQueueProcessor<...>.DisposeAsync` returns
  `ValueTask` — `src/Xpleria.BitFlow/AddQueueProcessor`4.cs:93`.

No counter-example was found: a search of `src/` for `async void` and for
non-`Async`-suffixed methods returning `Task`/`IAsyncEnumerable<T>` turned up nothing.

## 2. Trailing `CancellationToken cancellationToken = default`

Every awaitable public/protected member that can meaningfully observe cancellation
takes `CancellationToken cancellationToken = default` as its **last** parameter.
Verified on the full signature set of the four interfaces owning most of the surface:

- `IReadOnlyDataProvider<TKey, TDataType>` — all four members
  (`src/Xpleria.BitFlow.Abstractions/Providers/IReadOnlyDataProvider`2.cs:27,35,43,50,58`).
- `IDataProvider<TKey, TDataType>` (adds `DeleteAsync`, `GetOneAsync`, `UpdateAsync`) —
  `src/Xpleria.BitFlow/Providers/DataProvider`4.cs:38,41,44`.
- `IDataReceiver<T>`/`IReadOnlyDataReceiver<T>` — `AddedAsync`, `AddedRangeAsync`,
  `InitialListAsync`, `DeletedAsync`, `UpdatedAsync`, all `(..., CancellationToken
  cancellationToken = default)` —
  `src/Xpleria.BitFlow.Abstractions/Receivers/IReadOnlyDataReceiver`1.cs:25,33,43` and
  `IDataReceiver`1.cs:24,32`.
- `IEntityTable<TKey, TEntity>`/`EntityTable<TKey,TEntity,TDbContext>` — `AddAsync`,
  `AddRangeAsync`, `DeleteAsync`, `GetAllAsync`, `GetOneAsync`, `SaveChangesAsync`,
  `UpdateAsync` all take a trailing `cancellationToken = default`
  (`src/Xpleria.BitFlow.EFCore/EntityTable`3.cs:40,50,69,98-100,125,142,161`).

**One deliberate exception**: `IAddQueueProcessor<TDataType>.SetCancellationToken(CancellationToken
cancellationToken)` (`src/Xpleria.BitFlow.Abstractions/IAddQueueProcessor`1.cs:51`) has
no default and is **not itself awaitable** — it is a synchronous setter that registers
a callback (`AddQueueProcessor`4.cs:125-131`), not an async operation, so the
convention does not apply to it. This is correctly outside the convention's scope, not
a violation.

## 3. `Task` vs `Task<T>` vs `IAsyncEnumerable<T>` usage rule

The rule actually followed: **a single result or no result → `Task`/`Task<T>`; a
sequence whose items should be observable before the whole operation completes →
`IAsyncEnumerable<T>`.** No method buffers a sequence into `Task<List<T>>` or
`Task<IEnumerable<T>>` in the current interfaces — the lore doc's "Residual sync-shaped
API" complaint (an old `IReadOnlyDataProvider`2.cs:43` signature of `Task<IEnumerable<TDataType>>
ExecuteQueryAsync(Action<...>, ct)`) is **stale**: the live signature at
`IReadOnlyDataProvider`2.cs:43` is
`IAsyncEnumerable<TDataType> ExecuteQueryAsync(Func<IEnumerable<TDataType>, IEnumerable<TDataType>> query, CancellationToken cancellationToken = default)`
(since replaced by `ExecuteQueryAsync(DataQueryOptions<TDataType>? options = null, …)` — see
`docs/04-data-provider-model/`),
and the EF-specific `IDbProvider<TKey,TDataType,TEntity>.ExecuteQueryAsync`
(`src/Xpleria.BitFlow.EFCore.Abstractions/Providers/IDbProvider`3.cs:30`) uses the same
`IAsyncEnumerable<TDataType>` shape. The two abstractions are consistent today.

`IAsyncEnumerable<T>` producers consistently decorate the `CancellationToken` parameter
with `[EnumeratorCancellation]` (`System.Runtime.CompilerServices`) wherever the method
is an iterator (`yield return`/`await foreach` body):

- `MemoryReadOnlyDataProvider`5.cs:77,100,110` (`ExecuteQueryAsync`, `GetAllAsync`,
  `WhereAsync`).
- `EntityTable`3.cs:100` (`GetAllAsync`).
- `DbProvider`6.cs:66,84,97,122,135` (all five `IAsyncEnumerable` members).

## 4. Hooks are `Task<T>`-returning, not `bool`/`T`

`EntityTable<TKey,TEntity,TDbContext>`'s extensibility hooks (`AddHookAsync`,
`AddRangeHookAsync`, `DeleteHookAsync`, `GetHookAsync`, `UpdateHookAsync`) are all
`protected virtual Task<...>`-returning with default `Task.FromResult(...)` bodies
(`src/Xpleria.BitFlow.EFCore/EntityTable`3.cs:203,209,217,223,230`). This matters
because `agent-docs/01-lore/02-async-migration/0020-async-migration-progress.md:140` records these hooks as
still synchronous (`protected virtual bool`/`TEntity`) as an open gap — that claim is
**stale**; the hooks were converted to async in the work that produced
`CHANGELOG.md [0.2.0]`, and the live source confirms the conversion.

## 5. No remaining deviations found

Every public async-shaped member inspected across
`src/Xpleria.BitFlow.Abstractions`, `src/Xpleria.BitFlow`,
`src/Xpleria.BitFlow.EFCore.Abstractions`, and `src/Xpleria.BitFlow.EFCore` follows the
three conventions above. The only non-conforming-looking member
(`IAddQueueProcessor<TDataType>.SetCancellationToken`) is correctly non-conforming
because it is not an async operation.
