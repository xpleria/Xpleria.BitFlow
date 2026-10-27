> **Status: partially done** (verified 2026-10-26 against source). §2.1's claim that the
> `GetAll`/`GetMultiple` collapse is done still holds. §2.2's three remaining families
> (R1/R2/R3) are still open: `DbProvider`6.cs` still has 2 `ExecuteQueryAsync` + 1
> `WhereAsync` (the `Func<IEnumerable>` and `Func<IQueryable>` forms, `:66,84,122,135`),
> `MemoryReadOnlyDataProvider`5.cs` mirrors it with 1 `ExecuteQueryAsync` + 1 `WhereAsync`,
> and `EntityTable`3.cs` still threads a bare `includeRelatedEntities` bool through
> `AsQueryable`/`DeleteAsync`/`GetOneAsync`/`UpdateAsync`. This doc is the live plan —
> update §4's status table as items close rather than treating it as closed history.

# Refactor Plan: Replace Overload Explosions with Options Objects

**Origin:** Reviewer suggestion on the `EntityTable.GetMultiple` overload family.
**Scope:** Collapse parameter-forwarding overload families across the provider/table stack onto options records with sensible defaults.
**Status:** The headline item is already done. This document records what remains and the conventions to follow when adding to it.

---

## 1. Reviewer suggestion (verbatim)

> ### Replace overload explosions with options objects
>
> `EntityTable.GetMultiple` alone has 6+ overloads that just forward to each other with different defaults (`count`, `lastUpdated`, `predicate`, `orderBy`, `excludeRelatedEntities`). A single method taking a `QueryOptions` record (with sensible defaults) replaces all of them, is easier to extend later without another overload, and reads far better at call sites.

The three claims to satisfy are: **(a)** no forwarding overloads, **(b)** new filters added as properties not overloads, **(c)** readable call sites. Section 4 tracks each.

---

## 2. Current state

### 2.1 Already done — the `GetAll`/`GetMultiple` family

The specific family the reviewer named has been collapsed. `QueryOptions<TEntity>` exists at `src/Xpleria.BitFlow.EFCore.Abstractions/Config/QueryOptions`1.cs`:

```csharp
public sealed record QueryOptions<TEntity>(
    int Count = 0,
    DateTime? LastUpdated = null,
    Func<TEntity, bool>? Predicate = null,
    Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? OrderBy = null,
    bool IncludeRelatedEntities = false);
```

`IEntityTable`2` (`src/Xpleria.BitFlow.EFCore.Abstractions/IEntityTable`2.cs:63`) exposes exactly one streaming read:

```csharp
IAsyncEnumerable<TEntity> GetAllAsync(QueryOptions<TEntity>? options = null, CancellationToken cancellationToken = default);
```

`EntityTable`3.cs:98` implements it as a single `async IAsyncEnumerable` that composes `OrderBy` → `LastUpdated` filter → `Take(Count)`, then streams via `AsAsyncEnumerable().WithCancellation(...)`. There is no `GetMultiple`, no separate `GetAll`, and no forwarding overload chain. **Reviewer claim (a) is satisfied for this family.**

Call sites read well (claim (c)):

```csharp
await foreach (var entity in table.GetAllAsync(new QueryOptions<MyEntity>(Count: 100)))
{
    // ...
}
```

### 2.2 Not done — three overload families remain

| # | Location | Current shape | Problem |
|---|---|---|---|
| **R1** | `DbProvider`6.cs:66,78,96,110` + `:148,161` | **4× `ExecuteQueryAsync`**, 2× `WhereAsync` | See §3.1 — the worst remaining offender |
| **R2** | `EntityTable`2.cs` (`DeleteAsync`, `GetOneAsync`, `UpdateAsync`, `AsQueryable`) | `bool includeRelatedEntities` threaded through 4 signatures | See §3.2 — bool flag, not an options object |
| **R3** | `IReadOnlyDataProvider`2.cs:41,49` + `MemoryReadOnlyDataProvider`5.cs:77,100` | 2× `ExecuteQueryAsync`, 2× `WhereAsync` | See §3.1 — same shape, in-memory side |

---

## 3. Work items

### 3.1 [R1/R3] Collapse the `ExecuteQueryAsync` / `WhereAsync` family

**Problem.** `DbProvider`6` currently exposes four `ExecuteQueryAsync` overloads:

| Line | Signature | Source interface |
|---|---|---|
| 66 | `ExecuteQueryAsync(Action<IEnumerable<TDataType>>, ct)` | `IReadOnlyDataProvider`2` |
| 78 | `ExecuteQueryAsync(Func<IEnumerable<TDataType>, IEnumerable<TDataType>>, ct)` | `IReadOnlyDataProvider`2` |
| 96 | `ExecuteQueryAsync(Action<IQueryable<TEntity>>, ct)` | `IDbProvider`3.cs:29` |
| 110 | `ExecuteQueryAsync(Func<IQueryable<TEntity>, IQueryable<TEntity>>, ct)` | `IDbProvider`3.cs:39` |

plus two `WhereAsync` (`:148` on `TDataType`, `:161` on `TEntity`).

The two `TDataType` overloads **buffer the entire result set** before yielding — `DbProvider`6.cs:78-92` drains `GetAllAsync` into a `List<TDataType>`, applies the function, then yields. That directly contradicts playbook convention #6 ("use `IAsyncEnumerable<T>` … so callers can `await foreach` without buffering the whole result set"). The `Action<>` overload at `:66` is worse still: it allocates a throwaway single-element list per item and invokes the action on it, which is a no-op by construction.

**Target shape.** One method per query *form*, not per lambda flavour:

```csharp
// Xpleria.BitFlow.EFCore.Abstractions/Providers/QueryOptions`-style record
public sealed record DbQueryOptions<TEntity, TDataType>(
    Func<IQueryable<TEntity>, IQueryable<TEntity>>? Query = null,
    Func<TEntity, bool>? Predicate = null,
    Func<TEntity, TDataType> Map = null!,
    bool IncludeRelatedEntities = false,
    bool AsNoTracking = true);
```

```csharp
IAsyncEnumerable<TDataType> ExecuteQueryAsync(
    DbQueryOptions<TEntity, TDataType>? options = null,
    CancellationToken cancellationToken = default);
```

The `Action<>` overloads are dropped outright — they do nothing useful. The `Func<>` overloads collapse into the options record. `WhereAsync` is subsumed by `Predicate` and removed.

In-memory providers (`MemoryReadOnlyDataProvider`5.cs`, `IReadOnlyDataProvider`2.cs`) get the parallel non-generic-shape record in `Xpleria.BitFlow.Abstractions`, so the abstraction and the EF implementation stay symmetric. The current asymmetry — `IReadOnlyDataProvider` operating on `IEnumerable<TDataType>` while `IDbProvider`3` operates on `IQueryable<TEntity>` — is the root cause of the duplication and should be resolved as part of this, not papered over.

**Breaking change.** Yes. `IDbProvider`3.cs` and `IReadOnlyDataProvider`2.cs` are public package surface. Bundle with the `0.2.0` bump (§5).

### 3.2 [R2] Replace the `includeRelatedEntities` bool flag

**Problem.** `EntityTable`2.cs` threads `bool includeRelatedEntities = false` through four members, and `QueryOptions` carries the same bool as a fifth representation of the same concept. A bare `bool` at a call site is a readability problem the reviewer explicitly called out — `GetOneAsync(id, true)` communicates nothing.

Two options, pick one and be consistent:

**Option A (recommended) — one options record everywhere.** Fold `includeRelatedEntities` into a shared `QueryOptions` and give the single-item and mutation methods that same record:

```csharp
Task<TEntity?> GetOneAsync(TKey id, QueryOptions<TEntity>? options = null, CancellationToken cancellationToken = default);
Task DeleteAsync(TKey id, bool softDelete = true, QueryOptions<TEntity>? options = null, CancellationToken cancellationToken = default);
Task UpdateAsync(TEntity entity, QueryOptions<TEntity>? options = null, CancellationToken cancellationToken = default);
```

`softDelete` stays a positional bool because it is not a query-shaping concern and reads unambiguously by name at the call site. `DeleteAsync(id, softDelete: true, new QueryOptions<MyEntity>(IncludeRelatedEntities: true))` is self-documenting.

**Option B — keep the bool, rename the parameter.** Minimal churn, but does not satisfy the reviewer's readability point.

Note `EntityTable`3.cs:78-84` (`DeleteAsync`) already calls `IgnoreQueryFilters()` directly rather than going through `AsQueryable`, because soft-deleted rows must remain reachable for hard delete. Preserve that when refactoring.

### 3.3 Dead code to remove

`EntityTable`3.cs:232` declares a private helper that is now unreferenced:

```csharp
private IQueryable<TEntity> Query(bool includeRelatedEntities) => this.AsQueryable(includeRelatedEntities);
```

All call sites were inlined to `this.AsQueryable(...)` during the soft-delete work. Delete it.

---

## 4. Reviewer claims — acceptance criteria

| Claim | Criterion | Status |
|---|---|---|
| (a) "just forward to each other" — no forwarding overloads | `grep` for overloads that only delegate; none remain | ✅ for `GetAll`; ❌ §3.1, §3.2 |
| (b) "easier to extend later without another overload" | adding a new filter shape touches only `QueryOptions` + one method body, never a new signature | ⚠️ holds for `GetAllAsync`; ❌ §3.1, §3.2 |
| (c) "reads far better at call sites" | no unexplained positional bools | ❌ §3.2 |

---

## 5. Known `QueryOptions` limitations

Not strictly in the reviewer's scope, but they are the reason (b) is only partly true today. Fix while the record is being edited.

1. **`Predicate` is applied in memory, not in SQL.** `EntityTable`3.cs:116-121` filters *after* `AsAsyncEnumerable()`. A predicate is therefore never translated to SQL, and it cannot use operators EF cannot translate client-side. It should compose into the `IQueryable` before execution:

   ```csharp
   if (options.Predicate is not null)
   {
       query = query.Where(options.Predicate);
   }
   ```

   This moves the `if` out of the `await foreach` body and lets the DB do the work. **Behaviour change** — currently client-evaluated, will become server-evaluated. That is the fix, but it is not a pure refactor and must be called out in the changelog.

2. **No `Skip`/paging.** `Count` maps to `Take` only (`:111-114`), so there is no way to page. For a change-tracking-backed read this is arguably deliberate, but it should be a conscious decision, not an omission.

3. **`OrderBy` defaults to `LastUpdated` descending.** `EntityTable`3.cs:104` applies `OrderByDescending(entity => entity.LastUpdated)` when `options.OrderBy` is null. A default *ordering* is a behavioural default, not just a signature convenience — it belongs in the record's documentation so callers are not surprised.

4. **`LastUpdated` calls `.ToUniversalTime()`** at `:107`. If the stored value is already UTC this is a no-op, but the round-trip assumption is undocumented. `BaseModel` defaults `LastUpdated` to UTC, so this is consistent — just note it.

5. **No `AsNoTracking`.** Reads that only project to a `TDataType` (via `DbProvider`6.Map`) have no reason to track entities, but tracking is on. Adding `AsNoTracking` to the record is the natural extension and demonstrates claim (b).

---

## 6. Sequencing

```mermaid
graph TD
    A["Start"] --> B["§3.3 Remove dead Query helper"]
    B --> C["§5 Fix Predicate to compose into IQueryable"]
    C --> D["§3.2 Replace includeRelatedEntities bool"]
    D --> E["§3.1 Collapse ExecuteQueryAsync / WhereAsync"]
    E --> F["§5.2 Add Skip, §5.5 add AsNoTracking"]
    F --> G["Bump 0.2.0 + changelog"]
```

Do §3.2 before §3.1. Both touch `EntityTable`2` and the provider interfaces; doing the bool removal first keeps the later `ExecuteQueryAsync` collapse from having to re-visit the same signatures.

---

## 7. Definition of done

- [ ] `DbProvider`6` exposes **one** `ExecuteQueryAsync` and **no** `WhereAsync` overloads.
- [ ] `MemoryReadOnlyDataProvider`5` mirrors that shape; `IReadOnlyDataProvider`2` and `IDbProvider`3` are symmetric.
- [ ] No member of `IEntityTable`2` takes a bare `bool` for query shaping.
- [ ] Private `Query` helper deleted from `EntityTable`3.cs`.
- [ ] `options.Predicate` composed into the `IQueryable` before `AsAsyncEnumerable()`.
- [ ] `GetAllAsync` still returns `IAsyncEnumerable<TEntity>` and still honours `ct` on every stage.
- [ ] `dotnet build` clean on `net6.0` → `net10.0`; `dotnet test` green.
- [ ] Changelog records: overload collapse + **behaviour change** for server-side `Predicate` evaluation.
