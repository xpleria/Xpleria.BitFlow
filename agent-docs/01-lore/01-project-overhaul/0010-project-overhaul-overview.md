> **Status: superseded.** This is the original 9-point brainstorm that spawned the
> dedicated playbooks. Point 2 (async) → `agent-docs/01-lore/02-async-migration/0010-async-migration-playbook.md`
> (done). Point 3 (Lamar) → `agent-docs/01-lore/03-lamar-decoupling/` (done, merged PR #4).
> Point 4 (overload explosions) → `agent-docs/02-forge/02-overload-options-refactor/`
> (partially done). Points 1 (telescoping generics), 6 (project count/multi-targeting),
> 7 (client/server contract generation), and 9 (housekeeping) were never picked up into
> a dedicated doc — treat them as still
> open but unowned if revisiting this list. See `agent-docs/README.md` for current status.

## 1. Kill the "telescoping generics" pattern
This is the single biggest source of boilerplate. Nearly every core concept has a ladder of near-identical classes that only exist to supply a default for one more type parameter:

```
MemoryDataProvider<TKey, TDataType>
  → MemoryDataProvider<TKey, TDataType, TReceiver>
    → MemoryDataProvider<TKey, TDataType, TReceiver, TDataStore>
      → GenericMemoryDataProvider<TKey, TDataType, TReceiver, TDataStore, TStateProvider>
```
The same pattern repeats for `DbProvider`, `EntityTable`, `ReadOnlyDataProvider`, etc. — each with a 2/3/4/5-arity file. It works around C#'s lack of default generic parameters, but it multiplies your file count and cognitive load for basically no benefit. Options for the overhaul, roughly least-to-most invasive:
- Collapse to a single generic class per concept with the collaborators (receiver, store, state provider) resolved via DI defaults or a small `Options<T>`/builder object, instead of being generic parameters at all.
- If you truly need compile-time substitutability of each collaborator, generate the arity ladder with a Roslyn source generator instead of hand-maintaining it.
- Consider whether `TReceiver`/`TStateProvider` need to be generic type parameters at all vs. just injected instances — most of the time the caller wants "the default, but let me override one piece," which is what DI + virtual methods already gives you.

## 2. Make it async, top to bottom
There isn't a single `Task`/`async` method anywhere in the EF Core or provider layers — everything is synchronous, even though it sits in front of EF Core and a SignalR hub. For "modern, state-of-the-art," this is non-negotiable: `Task`-returning methods, `CancellationToken` parameters throughout, `IAsyncEnumerable<T>` for list/streaming queries, and EF Core's `ExecuteUpdateAsync`/`ExecuteDeleteAsync` for bulk soft-delete instead of load-then-save round trips.

## 3. Decouple from Lamar
The public API of the core library takes `IContainer` (Lamar's concrete container type) directly, e.g. `MemoryDataProvider(IContainer container, ...)`. That's a leaky abstraction — it forces every consumer onto Lamar. Depend on `IServiceProvider` (or `IServiceScopeFactory`) instead, which is what "generic and flexible" actually means for a library meant to be dropped into arbitrary host apps.

## 4. Replace overload explosions with options objects
`EntityTable.GetMultiple` alone has 6+ overloads that just forward to each other with different defaults (`count`, `lastUpdated`, `predicate`, `orderBy`, `excludeRelatedEntities`). A single method taking a `QueryOptions<TEntity>` record (with sensible defaults) replaces all of them, is easier to extend later without another overload, and reads far better at call sites.

## 5. Clean up the data model / soft-delete plumbing
- `IsDeleted` filtering is done manually per-query (`excludeRelatedEntities` flags everywhere) — use EF Core's `HasQueryFilter` for global soft-delete filtering instead, and only override it when a specific query truly needs to see deleted rows.
- The `Id` setter on `Entity` silently no-ops when assigned `Guid.Empty`, and `LastUpdated`'s setter silently reinterprets `DateTime.MinValue` as "generate a new timestamp." Both are surprising, hidden behavior baked into property setters — move that logic to explicit factory/update methods so it isn't invisible magic.
- Consider `DateTimeOffset` over `DateTime` + manual `ToUniversalTime()` juggling.
- Consider strongly-typed IDs instead of raw `TKey`/`Guid` scattered through every generic — pairs well with removing the arity explosion, since a single `Id<TEntity>` type eliminates a whole class of "which TKey am I" generic parameters.

## 6. Reduce project count / multi-targeting
- You're multi-targeting `net6.0`/`net7.0`/`net8.0` while pinning `Microsoft.EntityFrameworkCore` to `6.0.0` — that's already stale and the multi-targeting cost (triple the build/obj output, triple the test matrix) probably isn't buying you much. For "modern," I'd target just the current .NET LTS (8, or 9 if you're overhauling anyway) and drop the rest unless you have real external consumers pinned to older TFMs.
- The four DB-provider projects (`Sqlite`/`MySql`/`PostgreSQL`/`SqlServer`) are each a whole csproj wrapping essentially one `IDbSelector` implementation. That's a lot of project-file/NuGet ceremony for very little code — a single project with the four provider packages as optional dependencies, selected via DI registration, would cut four projects down to one without losing flexibility.

## 7. Modernize the client/server contract
The TS client hand-mirrors the C# DTOs (`base-model.ts`/`data-model.ts` duplicating `BaseModel`/`DataModel<TKey>`), and the hub layer dispatches on hardcoded strings (`'Add'`, `'Delete'`, `'Update'`). Two models that have to be kept in sync by hand is exactly the kind of boilerplate you're trying to remove. I'd generate the TS types from the C# side (NSwag, or a TypeSpec/OpenAPI contract) rather than hand-writing both, and give the hub methods a typed dispatch table instead of magic strings.

## 8. Modernize the concurrency primitives
`StateProvider.ExecuteThreadSafe` wraps a hand-rolled `lock` around a plain `Dictionary`. `ConcurrentDictionary<TKey, TValue>` (or `System.Threading.Channels` if you actually need ordered async work-queuing) removes this whole class and its lock-management boilerplate.

## 9. Housekeeping
- `obj`/`bin` folders are present in the archive you gave me — make sure `.gitignore` is actually excluding these; it inflates the repo and is a sign hygiene has slipped.
- File naming is inconsistent (`Xpleria.BitFLow.csproj` vs. folder `Xpleria.BitFlow` — capital L) — small, but worth fixing while you're renaming things anyway.
- I didn't find any test project in the archive — for a library with four DB backends and real-time sync, an xUnit + Testcontainers suite (spin up real Postgres/MySQL/SQL Server/SQLite) would catch a lot that hand-testing won't, and gives you a safety net for the overhaul itself.

---

If it'd help, I can start on any one of these concretely — e.g., sketch what the collapsed (non-arity-ladder) provider hierarchy would look like in code, or draft the `QueryOptions<T>` replacement for the `GetMultiple` overloads — just point me at which piece you want to tackle first.