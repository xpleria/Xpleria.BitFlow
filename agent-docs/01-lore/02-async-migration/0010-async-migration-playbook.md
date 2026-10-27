> **Status: done.** Shipped as CHANGELOG `[0.2.0]`. Kept verbatim for history — see
> `agent-docs/README.md` for the current verified state and `0020-async-migration-progress.md`
> (same folder) for the audit that confirmed it, including a 2026-10-27 progress
> update closing its remaining analyzer-list discrepancy. Renamed from
> `ASYNC_MIGRATION_PLAYBOOK.md` (lowercase-hyphen file naming) on 2026-10-27.

# BitFlow: Async-Top-to-Bottom Migration Playbook

**Audience:** AI coding agents (Claude Code or similar) working autonomously or semi-autonomously on the `Xpleria.BitFlow` solution.
**Goal:** Convert every synchronous I/O-adjacent method in the stack — in-memory providers, EF Core providers, entity tables, DI extensions — to `Task`-based async, with `CancellationToken` support throughout, without changing the public *shape* of the library more than necessary.

Work through the phases **in order**. Each phase only depends on phases before it. Do not start Phase *N* until Phase *N-1* compiles and its tests pass.

---

## 0. Non-negotiable conventions

Apply these consistently across every file you touch. Inconsistent application is worse than not migrating a file at all — flag it, don't guess.

1. **Naming.** Every method that becomes `Task`/`Task<T>`/`IAsyncEnumerable<T>` gets an `Async` suffix (`GetOne` → `GetOneAsync`). Do not keep both a sync and async method with the same name.
2. **CancellationToken.** Every new async method takes a `CancellationToken cancellationToken = default` as the **last** parameter. Pass it through to every awaited call beneath it — never swallow it, never create a new `CancellationToken.None` partway down the stack.
3. **ConfigureAwait.** This is library code consumed by unknown hosts (ASP.NET Core, console apps, tests). Use `.ConfigureAwait(false)` on every `await` inside the library projects (`Xpleria.BitFlow*`). Do **not** add it in application/consumer code or in the TypeScript client (not applicable there).
4. **No `async void`.** Anywhere you see event-handler-shaped code that needs to become async, return `Task` and make the caller await it. If it's a true fire-and-forget (e.g. a notification callback), wrap it explicitly and log exceptions — don't let them disappear.
5. **No sync-over-async and no async-over-sync.** Never add `.Result`, `.Wait()`, `.GetAwaiter().GetResult()`, or `Task.Run(() => syncMethod())` to bridge the two worlds. If you find yourself wanting to do this, it means a caller higher up the stack wasn't converted yet — go convert it instead.
6. **Streaming reads use `IAsyncEnumerable<T>`.** Any method that currently returns `IEnumerable<T>` by querying the database (`GetAll`, `GetMultiple`) should return `IAsyncEnumerable<T>` and use EF Core's `AsAsyncEnumerable()` under the hood, **not** `Task<List<T>>`, so callers can `await foreach` without buffering the whole result set.
7. **Single-item / mutation methods use `Task<T>`.** `GetOneAsync`, `AddAsync`, `UpdateAsync`, `DeleteAsync`, `SaveChangesAsync` return `Task<T>` / `Task`.
8. **Overload reduction happens in the same pass.** Several sync methods you're converting exist only as overload chains forwarding to each other with different defaults (see `EntityTable.GetMultiple`, 6+ overloads). While converting to async, collapse these into a single method taking a `QueryOptions<TEntity>` record with defaults, rather than recreating six async overloads. Don't do this collapsing as a separate pass — it's cheaper to do it while you're already rewriting the signature.
9. **Do not touch business logic.** This migration changes execution model, not behavior. If a method's logic looks wrong while you're in there, leave a `// TODO(async-migration):` comment and move on — don't fix it in this pass.

---

## 1. Phase order (bottom-up by project dependency)

```
Phase A  Xpleria.BitFlow.Abstractions           (interfaces — no implementation)
Phase B  Xpleria.BitFlow.EFCore.Abstractions     (interfaces — no implementation)
Phase C  Xpleria.BitFlow                          (in-memory providers, state, stores)
Phase D  Xpleria.BitFlow.EFCore                   (Entity/EntityTable/DbProvider, DI extensions)
Phase E  Xpleria.BitFlow.EFCore.{Sqlite,MySql,PostgreSQL,SqlServer}
Phase F  Any consumer / SignalR hub layer not included in this archive — locate it in the wider repo
Phase G  TypeScript client (xpleria-bit-flow)
Phase H  Tests, analyzers, cleanup
```

Convert interfaces before implementations. An interface method signature change is a breaking change to every implementer, so get the contract right once in Phase A/B, then make every implementation match it in later phases — don't iterate on the interface repeatedly.

---

## 2. Phase A — `Xpleria.BitFlow.Abstractions`

Files to change (add `Async` counterparts, remove the sync signatures once nothing implements them):

- ``IDataProvider`2.cs`` (wherever it lives) — `Add`, `Delete`, `Update`, `GetOne` → `AddAsync`, `DeleteAsync`, `UpdateAsync`, `GetOneAsync`, all `Task`-returning, all taking `CancellationToken`.
- ``IReadOnlyDataProvider`2.cs`` — read methods → `IAsyncEnumerable<T>` / `Task<T?>` as per the rules above.
- ``IFileDataProvider`1.cs``, ``IFileDataProvider`2.cs`` — same treatment for file-backed reads/writes; anything touching `System.IO` should use the `Async` file APIs (`File.ReadAllBytesAsync`, streams with `await using`).
- ``IDataReceiver`1.cs``, ``IReadOnlyDataReceiver`1.cs`` — the `Added`/`Updated`/`Deleted` callback methods should become `Task AddedAsync(T item, CancellationToken ct)` etc. **This is the one that will ripple furthest** — every provider that iterates `this.Receivers` and calls `receiver.Added(x)` needs to `await` it, in a loop, sequentially (don't parallelize receiver notification unless you've confirmed order doesn't matter — check `AddQueueProcessor`4.cs` for ordering assumptions first).
- `IStateProvider.cs`, ``IStateProvider`1.cs``, ``IReadOnlyStateProvider`1.cs`` — `ExecuteThreadSafe(Action)` / `ExecuteThreadSafe<T>(Func<T>)` need async-capable equivalents: `Task ExecuteThreadSafeAsync(Func<Task> action, CancellationToken ct)` and `Task<T> ExecuteThreadSafeAsync<T>(Func<Task<T>> func, CancellationToken ct)`. Keep the sync overloads only if you confirm something still legitimately needs sync locking (unlikely) — otherwise remove them.
- ``IDataStore`2.cs`` — decide whether the in-memory store itself needs async methods. It almost certainly doesn't (it's a `ConcurrentDictionary` wrapper, see Phase C) — leave it sync, but the **providers wrapping it** become async because they also notify receivers/state providers which may do async work.

**Acceptance for Phase A:** solution does not need to compile yet (implementations aren't updated), but every interface method list should be final — no further interface changes in later phases.

---

## 3. Phase B — `Xpleria.BitFlow.EFCore.Abstractions`

- ``IEntityTable`2.cs`` — `Add`, `AddRange`, `Delete`, `GetAll`, `GetMultiple` (all overloads), `GetOne`, `Update`, `SaveChanges` → async equivalents. This is where you do the overload collapse described in convention #8: replace the `GetMultiple` overload family with:
  ```csharp
  IAsyncEnumerable<TEntity> GetMultipleAsync(
      QueryOptions<TEntity> options,
      CancellationToken cancellationToken = default);
  ```
  where `QueryOptions<TEntity>` (new record, put it in `Xpleria.BitFlow.EFCore.Config` alongside `ITableConfig`) carries `Count`, `LastUpdated`, `Predicate`, `OrderBy`, `ExcludeRelatedEntities` as optional/defaulted properties.
- ``IDbProvider`2.cs``, ``IDbProvider`3.cs`` — mirror the `IDataProvider` changes from Phase A plus whatever EF-specific members exist.
- `IEntity.cs`, ``IEntity`1.cs``, ``IBaseEntity`1.cs`` — these are pure data-shape interfaces (`Id`, `IsDeleted`, `LastUpdated`). No async needed; leave alone.

**Acceptance for Phase B:** interface contracts finalized. Grep the whole repo for the old sync method names to confirm nothing outside `Xpleria.BitFlow*` references them before you delete the sync signatures — external consumers of these NuGet packages will break, which is expected and fine for a major-version bump (see §7).

---

## 4. Phase C — `Xpleria.BitFlow` (in-memory layer)

Work file by file. For each, the pattern is the same: implement the interface method from Phase A as `async Task`/`async Task<T>`/async-iterator, thread the `CancellationToken`, replace `lock` with an async-safe primitive where the critical section now contains an `await`.

### 4.1 `StateProviders/StateProvider.cs`
`lock (this.syncObject)` cannot contain an `await`. Replace with `SemaphoreSlim`:
```csharp
private readonly SemaphoreSlim gate = new(1, 1);

public async Task ExecuteThreadSafeAsync(Func<Task> action, CancellationToken cancellationToken = default)
{
    await this.gate.WaitAsync(cancellationToken).ConfigureAwait(false);
    try
    {
        await action().ConfigureAwait(false);
    }
    finally
    {
        this.gate.Release();
    }
}

public async Task<TReturn> ExecuteThreadSafeAsync<TReturn>(Func<Task<TReturn>> func, CancellationToken cancellationToken = default)
{
    await this.gate.WaitAsync(cancellationToken).ConfigureAwait(false);
    try
    {
        return await func().ConfigureAwait(false);
    }
    finally
    {
        this.gate.Release();
    }
}
```
Dispose the `SemaphoreSlim` — make `StateProvider` implement `IDisposable` (or `IAsyncDisposable`) if it doesn't already, and check every place one is constructed to make sure it's disposed.

### 4.2 ``Stores/DataStore`2.cs``
This is a pure in-memory `Dictionary`/`Map` wrapper — no I/O. Switch the backing field to `ConcurrentDictionary<TKey, TObject>` so reads don't need to go through `StateProvider` locking at all, and leave its own methods synchronous. This removes a chunk of async ceremony from the hot path rather than adding to it — flag this explicitly in your PR description as "kept sync, backed by ConcurrentDictionary" so a reviewer doesn't think you missed it.

### 4.3 ``Providers/MemoryDataProvider`2/3/4.cs``, ``GenericMemoryDataProvider`2/3/4/5.cs``
- `Add(TDataType)` → `AddAsync(TDataType, CancellationToken)`. Body wraps in `this.StateProvider.ExecuteThreadSafeAsync(async () => this.AddInternalAsync(dataObject, ct), ct)`.
- `DeleteInternal`/`UpdateInternal`/`AddInternal` (protected, non-locking helpers) → `DeleteInternalAsync` etc. Inside, the `foreach (var receiver in this.Receivers) { receiver.Deleted(deletedObject); }` loop becomes:
  ```csharp
  foreach (var receiver in this.Receivers)
  {
      await receiver.DeletedAsync(deletedObject, cancellationToken).ConfigureAwait(false);
  }
  ```
  Keep this sequential unless you've verified receiver ordering doesn't matter — do not switch to `Task.WhenAll` without checking `AddQueueProcessor`4.cs` first, since that class implies ordering matters for queued processing.
- `GetOne` → `GetOneAsync` — trivial, no real I/O here, but keep the signature consistent with the EF-backed implementation so callers can be generic over both.

### 4.4 ``Providers/FileDataProvider`2/3/4/5.cs``
Any `File.ReadAllBytes`/`File.WriteAllBytes`/`File.Exists`-style calls become their `Async` counterparts with `await using` streams where applicable.

### 4.5 ``Receivers/EmptyDataReceiver`1.cs``, ``EmptyReadOnlyDataReceiver`1.cs``
Trivial no-op implementations — just change the signatures to match the new interface and `return Task.CompletedTask;`.

### 4.6 ``AddQueueProcessor`4.cs``
Read this file carefully before touching it — it's the one place ordering/queuing semantics are explicit. Convert its processing loop to `async Task` and make sure whatever queue primitive it uses is either already async-compatible or gets swapped for `System.Threading.Channels.Channel<T>`, which is the modern replacement for a hand-rolled thread-safe queue and composes naturally with `await foreach`.

**Acceptance for Phase C:** `Xpleria.BitFlow` compiles standalone with no sync-over-async, no `.Result`/`.Wait()`. Unit tests for the in-memory providers pass under a `ThreadPool`-starved test (see Phase H) to catch accidental sync blocking.

---

## 5. Phase D — `Xpleria.BitFlow.EFCore`

### 5.1 ``EntityTable`3.cs``
This is the biggest single file to convert. Concrete mapping:

| Old (sync)                                   | New (async)                                                        |
|-----------------------------------------------|----------------------------------------------------------------------|
| `Add(TEntity)`                                 | `AddAsync(TEntity, CancellationToken)` — `context.Add` is already non-blocking (it's `SaveChanges` that hits the DB), but make the method async anyway for interface consistency and future-proofing (e.g. hooks that do async validation). |
| `AddRange(IEnumerable<TEntity>)`               | `AddRangeAsync(IEnumerable<TEntity>, CancellationToken)` |
| `AsQueryable()` / `AsQueryable(bool)`          | Keep `IQueryable<TEntity>` return type — `IQueryable` composition itself is fine to stay sync; it's only *executing* the query that needs to be async. Do not try to make `AsQueryable` itself async. |
| `Delete(TKey, bool, bool)`                     | `DeleteAsync(TKey id, bool softDelete = true, CancellationToken cancellationToken = default)`. Use `context.Set<TEntity>().SingleOrDefaultAsync(...)`. Once you've added the EF Core global query filter for `IsDeleted` (see Architecture §1 below), the `excludeRelatedEntities`/soft-delete-aware querying collapses significantly — do that filter change in the same PR since it changes this method's body anyway. |
| `GetAll(...)` 4 overloads                      | Collapse to `GetAllAsync(QueryOptions<TEntity>? options = null, CancellationToken cancellationToken = default)` returning `IAsyncEnumerable<TEntity>`, backed by `dbSet.AsAsyncEnumerable()`. |
| `GetMultiple(...)` 6 overloads                 | Collapse into the same `GetAllAsync(QueryOptions<TEntity>, ...)` — `GetAll` and `GetMultiple` are the same operation with different default `QueryOptions`, they don't need to be two methods. |
| `GetOne(TKey)` / `GetOne(TKey, bool)`          | `GetOneAsync(TKey id, bool excludeRelatedEntities = false, CancellationToken cancellationToken = default)` using `SingleOrDefaultAsync`. |
| `SaveChanges()`                                | `SaveChangesAsync(CancellationToken cancellationToken = default)` using `context.SaveChangesAsync(cancellationToken)`. Keep the existing `try/catch` for `DbUpdateConcurrencyException`/`DbUpdateException`. |
| `Update(TEntity)` / `Update(TEntity, bool)`    | `UpdateAsync(TEntity, bool excludeRelatedEntities = false, CancellationToken cancellationToken = default)` — internally calls the new `GetOneAsync`. |

Hooks (`AddHook`, `DeleteHook`, `GetHook`, `UpdateHook`, `Include`) are currently synchronous virtual methods meant for overriding in derived classes. Decide deliberately:
- If no current override does I/O, you can leave them sync and just call them from within the async methods (this is fine — a sync hook called from an async method is not "sync-over-async," it's just a sync method).
- If you want to *allow* future overrides to do async work (e.g. an async validation hook), make them `Task<bool> AddHookAsync(...)` etc. now, so you don't have another breaking-change pass later. **Recommended**: do this now, since this is exactly the kind of ripple you want to absorb in one migration rather than two.

### 5.2 ``Providers/DbProvider`4/5/6.cs``
Same treatment as `GenericMemoryDataProvider` in Phase C — these call into `EntityTable`, so once 5.1 is done, these mostly become "await instead of call" changes plus the interface signature updates from Phase B.

### 5.3 `Extensions/ServiceCollectionServiceExtensions.cs`
`AddDbContext<TDbContext, TDbConfig, TDbSelector>` itself doesn't need to become async — it's DI registration, not runtime I/O — but check `IDbSelector.SelectDatabase` (see Phase E) doesn't do any blocking I/O (e.g. resolving a connection string from a remote config service). If it does, that's a separate architectural conversation, not part of this pass — flag it, don't convert it silently.

### 5.4 `Extensions/ModelBuilderExtension.cs`
This runs during `OnModelCreating`, which EF Core calls synchronously by design — leave it alone.

### 5.5 Global query filter for soft delete (do this alongside 5.1)
In whatever `DbContext.OnModelCreating` lives in the consuming app (not in this archive — locate it), or in `ModelBuilderExtension.cs` if that's where entity configuration is centralized, add:
```csharp
modelBuilder.Entity<TEntity>().HasQueryFilter(e => !e.IsDeleted);
```
for every entity implementing `IEntity`. This removes the need for `excludeRelatedEntities`-style manual filtering in most call sites, which is why it belongs in this same pass rather than a separate cleanup — otherwise you're writing the async version of logic you're about to delete.

**Acceptance for Phase D:** `Xpleria.BitFlow.EFCore` compiles. Integration tests (Phase H) against a real SQLite file pass.

---

## 6. Phase E — Database provider projects

`SqliteSelector.cs`, `MySqlSelector.cs`, `PostgreSqlSelector.cs`, `SqlServerSelector.cs` implement `IDbSelector.SelectDatabase(DbContextOptionsBuilder, IDatabaseConfig)`, which just configures an options builder (`UseSqlite(...)`, `UseNpgsql(...)`, etc.) — no actual I/O happens here. **These do not need to become async.** Confirm this by reading each file; if any of them do something unexpected (e.g. a synchronous connectivity check), flag it rather than silently wrapping it in `Task.Run`.

---

## 7. Phase F — Locate and convert the hub/consumer layer

This archive contains the data/provider layers but not the SignalR hub server-side code that the TypeScript client (`hub.sendMessage('Add', obj)`, `'Deleted'`/`'Updated'` hub methods) talks to. Before declaring this migration done:
1. Locate the SignalR `Hub` subclass(es) in the wider repository.
2. Confirm every hub method is already `async Task` (ASP.NET Core SignalR requires/expects this) and that it now calls the `*Async` provider methods from Phase C/D with a `CancellationToken` sourced from `Context.ConnectionAborted` where appropriate.
3. If the hub currently calls any now-deleted sync method name, this is where compilation will actually fail first — treat hub build errors as your primary signal that Phases A–D are complete and consistent.

---

## 8. Phase G — TypeScript client (`xpleria-bit-flow`)

The client is already `Promise`-based (`add`, `delete`, `update` on `DataService` all return `Promise<T>`), so there's no sync→async conversion needed here. Two things worth doing in the same pass since you're touching the surrounding contract anyway:
1. **Cancellation.** Add optional `AbortSignal` parameters to `add`/`delete`/`update`/`addToDatabase`/etc. so callers can cancel in-flight hub calls, mirroring the `CancellationToken` plumbing you just added server-side. This is not required for correctness but keeps the two sides of the contract symmetric.
2. **Typed hub methods.** Replace the string-keyed `registerHubMethod('Deleted')`/`'Updated'` pattern with a typed map, since you're already touching every call site that references these method names while verifying the async server changes didn't rename anything the client depends on.

Do not change `EventEmitter`/RxJS `Subscription` usage — that's a separate concern from this migration.

---

## 9. Phase H — Tests, analyzers, and guardrails

1. **Enable analyzers that catch regressions automatically**, in `Directory.build.props` or a shared `.editorconfig`:
   - `CA2007` (Do not directly await a Task without ConfigureAwait) — set to `error` in the four library projects, `none`/`suggestion` in test/consumer projects.
   - `CA1849` (Use async methods when in an async method) — `error`.
   - `VSTHRD003`/`VSTHRD103`/`VSTHRD110` if you add the `Microsoft.VisualStudio.Threading.Analyzers` package — catches sync-over-async and fire-and-forget mistakes that `CA` rules miss.
2. **Add a "no blocking" test.** A test that runs the in-memory and EF-backed providers under a constrained `SynchronizationContext` (or simply asserts no `Thread.Sleep`/`.Result`/`.Wait()` via a Roslyn syntax-tree scan of the four library projects) prevents this migration from regressing silently later.
3. **Update every existing test** to `async Task` test methods, awaiting the new APIs. If there's no existing test project in the repo, create one (xUnit) covering at minimum: `EntityTable` CRUD against SQLite (fast, no external service), and one integration test per remaining provider (Postgres/MySQL/SQL Server) using Testcontainers, gated behind a category/trait so they're skippable in fast local runs.
4. **Grep for leftovers** before calling this done:
   ```
   grep -rn "\.Result\b" src/ --include=*.cs
   grep -rn "\.Wait(\?)\b" src/ --include=*.cs
   grep -rn "GetAwaiter().GetResult()" src/ --include=*.cs
   grep -rn "Task.Run(" src/ --include=*.cs
   ```
   Every hit needs a justification comment or a fix.

---

## 10. Versioning and rollout note

Every public interface in Phases A/B changes signatures — this is a **breaking change** for any external consumer of these NuGet packages. Bump the major version (all four `.csproj` files currently sit at `0.1.0` — treat this as the point where you'd go to `0.2.0` if still pre-1.0, or `1.0.0`/`2.0.0` if already published as stable). Do not attempt to preserve the old sync methods as `[Obsolete]` shims alongside the new async ones "for compatibility" — that reintroduces the overload-explosion problem this migration is partly meant to fix. A clean breaking release with a migration note in the changelog is the better trade here.

---

## Definition of done

- [ ] Every method in the four `.cs` interface projects that touches I/O (memory-store mutation counts, since it notifies receivers/state providers) is `Task`/`Task<T>`/`IAsyncEnumerable<T>`-returning and takes a trailing `CancellationToken`.
- [ ] No `.Result`, `.Wait()`, `.GetAwaiter().GetResult()`, or `Task.Run`-wrapped sync call remains in `Xpleria.BitFlow*` (grep in §9.4 is clean).
- [ ] `GetAll`/`GetMultiple` overload families are collapsed into single `*Async(QueryOptions<T>, CancellationToken)` methods.
- [ ] Soft-delete filtering uses an EF Core global query filter, not manual `excludeRelatedEntities` threading, wherever that simplification was possible.
- [ ] `StateProvider` locking uses `SemaphoreSlim`, not `lock`, and is disposed correctly.
- [ ] `CA2007`/`CA1849` are enabled and clean in the four library projects.
- [ ] All existing tests converted to async; new EntityTable/provider tests exist if none did before.
- [ ] Hub layer (Phase F) located, confirmed compiling against the new async signatures.
- [ ] Changelog entry documents this as a breaking change with the new major version.
