# Overload Options Refactor — Implementation Plan

Source design: `0010-overload-options-refactor-playbook.md` (unmodified by this plan). This plan
stages the remaining work (§3.1, §3.2, §3.3, §5) in the dependency order given by
that document's §6 sequencing diagram. Every line reference below was re-verified
against actual source on 2026-10-26 — see **§0** before relying on any of it.

---

## §0. Branch/source-tree mismatch — resolved

A previous pass of this plan was written while `docs/agent-docs-consolidation` was
checked out on top of `master`, before it contained the async-top-to-bottom
migration — every line reference in that pass had to be sourced via `git show
origin/feature/async-top-to-bottom:<path>` instead of the live tree, and §1–§6 were
blocked pending a merge/rebase decision.

That mismatch is now resolved. `docs/agent-docs-consolidation` is confirmed to
contain the async migration directly:

- `git merge-base --is-ancestor origin/feature/async-top-to-bottom HEAD` → `YES`.
- `grep -rn "ExecuteQueryAsync\|WhereAsync" src/Xpleria.BitFlow.EFCore/Providers/DbProvider*.cs src/Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider*.cs` and `grep -n "includeRelatedEntities" src/Xpleria.BitFlow.EFCore/EntityTable*.cs` both return real hits directly against the checked-out files — no `git show` needed.
- `QueryOptions<TEntity>` exists at `src/Xpleria.BitFlow.EFCore.Abstractions/Config/QueryOptions`1.cs`, and `CHANGELOG.md` exists at the repo root with a `## [0.2.0]` entry documenting the migration.

Every line number cited in §1–§6 below has been re-verified directly against this
branch's live checked-out tree (plain file reads, not `git show`) as of this pass.
Work can proceed against §1–§6 as staged; no merge/rebase decision is needed.

---

## §1. [§3.3] Remove dead `Query(bool)` helper

**Re-verification result: this item does not exist.** Direct read of the live
`src/Xpleria.BitFlow.EFCore/EntityTable`3.cs` plus `grep -n "private IQueryable<TEntity> Query"`
against it → no match. The file is 231 lines total and ends at `UpdateHookAsync`;
there is no `Query(bool includeRelatedEntities) => this.AsQueryable(includeRelatedEntities)`
helper anywhere in it. The source doc's §3.3 claim (citing `EntityTable`3.cs:232`)
does not match the current checked-out file.

- [ ] **Drop this work item from the plan** (nothing to delete). If a future rebase
      reintroduces the helper (e.g. from an older intermediate commit), re-grep
      before acting — do not delete code you have not re-confirmed is dead.

---

## §2. [§5.1] Compose `Predicate` into the `IQueryable` instead of filtering post-materialization

**Verified current state** (live checked-out `src/Xpleria.BitFlow.EFCore/EntityTable`3.cs`, `GetAllAsync`, lines 98–122):

```csharp
public virtual async IAsyncEnumerable<TEntity> GetAllAsync(
    QueryOptions<TEntity>? options = null,
    [EnumeratorCancellation] CancellationToken cancellationToken = default)
{
    options ??= new QueryOptions<TEntity>();
    IQueryable<TEntity> query = this.AsQueryable(options.IncludeRelatedEntities);
    query = options.OrderBy?.Invoke(query) ?? query.OrderByDescending(entity => entity.LastUpdated);   // line 104
    if (options.LastUpdated is DateTime lastUpdated)
    {
        query = query.Where(entity => entity.LastUpdated > lastUpdated.ToUniversalTime());             // line 107
    }

    if (options.Count > 0)
    {
        query = query.Take(options.Count);                                                             // lines 110-113
    }

    await foreach (var entity in query.AsAsyncEnumerable().WithCancellation(cancellationToken).ConfigureAwait(false))
    {
        if (options.Predicate is null || options.Predicate(entity))                                     // line 117 — in-memory filter, inside the stream
        {
            yield return await this.GetHookAsync(entity, cancellationToken).ConfigureAwait(false);
        }
    }
}
```

`Predicate` (line 117) is checked per-entity *after* the entity has already been
materialized out of `AsAsyncEnumerable()` — it never reaches SQL. This matches the
source doc's §5.1 claim in substance. Confirmed current line numbers against the
live tree: `:98-122` for the whole method, `:117` for the `Predicate` check
specifically.

- [ ] Move the `Predicate` check out of the `await foreach` body and compose it into
      `query` before `Take`/`AsAsyncEnumerable()`, i.e. add
      `if (options.Predicate is not null) { query = query.Where(options.Predicate); }`
      alongside the existing `OrderBy`/`LastUpdated` composition (around current line
      104–108), and delete the `if (options.Predicate is null || ...)` guard inside
      the `await foreach` (line 117).
- [ ] **Behaviour change — record for changelog (see 0030-overload-options-refactor-progress.md):** `Predicate` was
      client-evaluated after `Take(options.Count)`; moving it before `Take` makes
      filtering happen before the count is applied, which can change *which* rows a
      bounded (`Count > 0`) query returns, not just where the filter executes. This
      is explicitly flagged in the source doc (§5.1) as "not a pure refactor."
- [ ] Confirm `Func<TEntity, bool> Predicate` cannot be translated to SQL as-is
      (it is a compiled delegate, not an `Expression<Func<TEntity,bool>>`) — composing
      it into `IQueryable.Where` still forces client-side evaluation via EF Core's
      enumerable fallback unless the record's `Predicate` type is changed to
      `Expression<Func<TEntity,bool>>`. Decide explicitly whether this step also
      changes that type (bigger breaking change) or knowingly keeps client-side
      evaluation while still moving the `if` out of the `foreach` body for reasons of
      code clarity alone. Record the decision in 0030-overload-options-refactor-progress.md before writing code.

---

## §3. [§3.2 / R2] Replace the `includeRelatedEntities` bool flag

**Verified current state** (live checked-out tree): the bool is threaded through
exactly four members, confirmed by direct grep against `EntityTable`3.cs` and
`IEntityTable`2.cs`:

| File | Line | Member |
|---|---|---|
| `src/Xpleria.BitFlow.EFCore.Abstractions/IEntityTable`2.cs` | 41 | `Task DeleteAsync(TKey id, bool softDelete = true, bool includeRelatedEntities = false, ...)` |
| `src/Xpleria.BitFlow.EFCore.Abstractions/IEntityTable`2.cs` | 46 | `IQueryable<TEntity> AsQueryable(bool includeRelatedEntities = false)` |
| `src/Xpleria.BitFlow.EFCore.Abstractions/IEntityTable`2.cs` | 53 | `Task<TEntity?> GetOneAsync(TKey id, bool includeRelatedEntities = false, ...)` |
| `src/Xpleria.BitFlow.EFCore.Abstractions/IEntityTable`2.cs` | 71 | `Task UpdateAsync(TEntity entity, bool includeRelatedEntities = false, ...)` |
| `src/Xpleria.BitFlow.EFCore/EntityTable`3.cs` | 62 | `AsQueryable` implementation |
| `src/Xpleria.BitFlow.EFCore/EntityTable`3.cs` | 69 | `DeleteAsync` implementation |
| `src/Xpleria.BitFlow.EFCore/EntityTable`3.cs` | 125 | `GetOneAsync` implementation |
| `src/Xpleria.BitFlow.EFCore/EntityTable`3.cs` | 161 | `UpdateAsync` implementation |

This matches the source doc's R2 claim: exactly `AsQueryable`/`DeleteAsync`/
`GetOneAsync`/`UpdateAsync`, four members, no more, no fewer.

Also verified: `EntityTable`3.cs:78` (`DeleteAsync`) calls
`context.Set<TEntity>().IgnoreQueryFilters().SingleOrDefaultAsync(...)` directly
rather than going through `AsQueryable`/`Include` — confirms the doc's note at §3.2
("soft-deleted rows must remain reachable for hard delete") still holds; preserve
this when refactoring.

- [ ] Choose Option A from the source doc (one options record everywhere) given
      Option B was only offered as a fallback and does not satisfy reviewer claim (c).
- [ ] Change `IEntityTable`2.cs` signatures (lines 41, 46, 53, 71) to take
      `QueryOptions<TEntity>? options = null` in place of the bare
      `bool includeRelatedEntities = false`, keeping `softDelete` as a separate
      positional bool on `DeleteAsync` per the doc's rationale.
- [ ] Update `EntityTable`3.cs` implementations at lines 62, 69, 125, 161 to accept
      and read `options?.IncludeRelatedEntities ?? false` instead of the bare bool
      parameter.
- [ ] Update `DeleteHookAsync` (`EntityTable`3.cs:217`, also threads
      `includeRelatedEntities`) to match the new signature shape for consistency.
- [ ] Update all call sites across `src/` that pass `includeRelatedEntities`/
      `softDelete` to these four members. Re-run against the live tree:
      `grep -rn "\.AsQueryable(true\|\.AsQueryable(false\|GetOneAsync(.*true\|GetOneAsync(.*false\|UpdateAsync(.*true\|UpdateAsync(.*false\|DeleteAsync(.*true\|DeleteAsync(.*false" src/`
      — confirmed: no call site passes a bare positional `true`/`false` literal; the
      only matches are the four signature declarations themselves plus two named-
      argument call sites in `DbProvider`6.cs`: `DeleteAsync(id, softDelete: false,
      includeRelatedEntities: false, ...)` (line 217) and `UpdateAsync(entity,
      includeRelatedEntities: false, ...)` (line 243). Both will need updating to
      pass the new `QueryOptions`-shaped parameter once §3's signature change lands.

---

## §4. [§3.1 / R1 / R3] Collapse `ExecuteQueryAsync` / `WhereAsync` overload families

**Verified current state on the live checked-out tree:**

### R1 — `src/Xpleria.BitFlow.EFCore/Providers/DbProvider`6.cs`

| Line | Signature | Buffers before yielding? |
|---|---|---|
| 66–81 | `ExecuteQueryAsync(Func<IEnumerable<TDataType>, IEnumerable<TDataType>> query, ct)` | **Yes** — drains the source `await foreach` into `var results = new List<TDataType>()` (lines 69–73) before invoking `query` and yielding. |
| 84–94 | `ExecuteQueryAsync(Func<IQueryable<TEntity>, IQueryable<TEntity>> query, ct)` | No — streams via `entities.AsAsyncEnumerable()` (line 90), yields per entity. |
| 122–132 | `WhereAsync(Func<TDataType, bool> predicate, ct)` | No — streams via `await foreach` over `this.GetAllAsync(ct)` (line 125), yields per matching item. |
| 135–145 | `WhereAsync(Func<TEntity, bool> predicate, ct)` | No — streams via `await foreach` over `this.EntityTable.GetAllAsync(...)` (line 138), yields per matching entity. |

**Correction to the source doc:** §3.1 of `0010-overload-options-refactor-playbook.md` claims "the
two `TDataType` overloads **buffer the entire result set** before yielding." Verified:
only the `ExecuteQueryAsync(Func<IEnumerable,...>)` overload (line 66) buffers into a
`List<TDataType>`. The `WhereAsync(Func<TDataType, bool>)` overload (line 122) does
**not** buffer — it streams per-item through the underlying `GetAllAsync`. Only one
of the two `TDataType`-shaped overloads has the buffering problem the doc describes;
say so precisely in any follow-up PR description rather than repeating the doc's
blanket claim.

The `Action<>`-flavoured overloads the doc says to "drop outright" (its own historical
§3.1 example referencing `:66,78,96,110` four-overload shape) are **not present** in
the current `DbProvider`6.cs` — that file only has the four `Func<>`/`WhereAsync`
members listed above, no `Action<>` overloads. Re-verify this specific sub-claim too
before deleting anything described as an `Action<>` overload; it may already be gone.

### R3 — in-memory mirror

| File | Line | Signature |
|---|---|---|
| `src/Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider`5.cs` | 77–97 | `ExecuteQueryAsync(Func<IEnumerable<TDataType>, IEnumerable<TDataType>> query, ct)` |
| `src/Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider`5.cs` | 110–117 | `WhereAsync(Func<TDataType, bool> predicate, ct)` — buffers via explicit `this.DataStore.Values.ToList().Where(predicate)` |
| `src/Xpleria.BitFlow.Abstractions/Providers/IReadOnlyDataProvider`2.cs` | 43 | `IAsyncEnumerable<TDataType> ExecuteQueryAsync(Func<IEnumerable<TDataType>, IEnumerable<TDataType>> query, ct)` interface decl |
| `src/Xpleria.BitFlow.Abstractions/Providers/IReadOnlyDataProvider`2.cs` | 58 | `IAsyncEnumerable<TDataType> WhereAsync(Func<TDataType, bool> predicate, ct)` interface decl |
| `src/Xpleria.BitFlow.EFCore.Abstractions/Providers/IDbProvider`2.cs` | 29 | `IAsyncEnumerable<TEntity> ExecuteQueryAsync(...)` (non-generic-`TDataType` form) |
| `src/Xpleria.BitFlow.EFCore.Abstractions/Providers/IDbProvider`3.cs` | 30 | `ExecuteQueryAsync` interface decl |
| `src/Xpleria.BitFlow.EFCore.Abstractions/Providers/IDbProvider`3.cs` | 53 | `WhereAsync` interface decl |

(Source doc cited `IReadOnlyDataProvider`2.cs:41,49`; confirmed current lines are 43
and 58 against the live tree — a small, now-stable drift from the source doc's
original citation.)

- [ ] Add `DbQueryOptions<TEntity, TDataType>` record (per the doc's §3.1 target
      shape) to `Xpleria.BitFlow.EFCore.Abstractions` (sibling location to
      `QueryOptions`1.cs` at `src/Xpleria.BitFlow.EFCore.Abstractions/Config/`).
- [ ] Add the parallel non-generic-`TDataType` options record to
      `Xpleria.BitFlow.Abstractions` for the `IReadOnlyDataProvider`2`/
      `MemoryReadOnlyDataProvider`5` side, resolving the `IEnumerable`/`IQueryable`
      asymmetry the doc calls out (§3.1, final paragraph).
- [ ] Collapse `DbProvider`6.cs` lines 66–145 (both `ExecuteQueryAsync` overloads
      and both `WhereAsync` overloads) into a single
      `ExecuteQueryAsync(DbQueryOptions<TEntity, TDataType>? options = null, ct)`.
      Preserve the streaming behaviour of the `84–94` and `122–145` members; do not
      reintroduce the line-66 buffering pattern into the collapsed method.
- [ ] Mirror the collapse in `MemoryReadOnlyDataProvider`5.cs` (lines 77–117) using
      the non-generic record from the previous checkbox.
- [ ] Update `IDbProvider`2.cs:29`, `IDbProvider`3.cs:30,53`, and
      `IReadOnlyDataProvider`2.cs:43,58` interface declarations to match the
      collapsed signatures.
- [ ] Re-run `grep -rn "ExecuteQueryAsync\|WhereAsync"` against the four touched
      files; confirm **one** `ExecuteQueryAsync` member per class/interface and
      **zero** `WhereAsync` members remain (per the doc's §7 Definition-of-done items
      1–2).

---

## §5. [§5.2, §5.5] Add `Skip`/paging and `AsNoTracking`

**Verified current state:** `GetAllAsync` (`EntityTable`3.cs:98-122`, see §2 above)
has no `Skip` call anywhere and no `.AsNoTracking()` call anywhere in the method or
in `AsQueryable` (line 62). Both source-doc claims (§5.2, §5.5) hold as described.

- [ ] Add `int Skip = 0` to `QueryOptions<TEntity>` (currently at
      `src/Xpleria.BitFlow.EFCore.Abstractions/Config/QueryOptions`1.cs`, a 5-property
      record: `Count`, `LastUpdated`, `Predicate`, `OrderBy`, `IncludeRelatedEntities`)
      and to `DbQueryOptions<TEntity, TDataType>` added in §4.
- [ ] Apply `.Skip(options.Skip)` in `GetAllAsync` before `.Take(options.Count)`
      (current `Take` call at line 110–113) — order matters: `Skip` must precede
      `Take` for paging semantics to be correct.
- [ ] Add `bool AsNoTracking = true` to both options records (the doc's target shape
      in §3.1 already lists this property on `DbQueryOptions`; add the matching
      property to `QueryOptions<TEntity>` too, since `GetAllAsync` projects to
      `TEntity` directly and currently always tracks).
- [ ] Apply `.AsNoTracking()` conditionally in `AsQueryable`/`GetAllAsync` based on
      the new flag; default `true` since the majority of reads do not need tracking,
      but verify this does not break any write-after-read call sites that rely on the
      entity already being tracked (e.g. `UpdateAsync` → `GetOneAsync` at
      `EntityTable`3.cs:174` — that call must keep tracking on, i.e. pass
      `AsNoTracking: false` explicitly or exempt `GetOneAsync` from the new default).

---

## §6. Version bump and changelog

**Verified current state:** `build/common.prod.props` pins `<Version>0.1.0</Version>`
on this branch — the async migration's own `0.2.0` bump has **not** actually landed
in the build props, even though `CHANGELOG.md` (present at the repo root on this
branch, confirmed via direct file read) already documents a `## [0.2.0] - 2026-09-30`
entry.

- [ ] Resolve the `CHANGELOG.md` says `0.2.0` / `common.prod.props` says `0.1.0`
      inconsistency as part of landing this work — either bump `common.prod.props`
      to `0.2.0` now (if the async migration's breaking changes are being released
      together with this one) or add a new `## [0.3.0]` entry if the async migration
      already shipped separately. Decide and state the choice explicitly before
      editing — do not silently pick one.
- [ ] Add a changelog entry documenting: the `ExecuteQueryAsync`/`WhereAsync`
      collapse (§4), the `includeRelatedEntities` bool → options-record change (§3),
      `Skip`/`AsNoTracking` additions (§5), and — called out separately, in its own
      bullet, not folded into "refactor" language — the **Predicate now evaluated
      before `Take`** behaviour change from §2.
- [ ] Bump whichever `<Version>` is decided on in the first checkbox.
