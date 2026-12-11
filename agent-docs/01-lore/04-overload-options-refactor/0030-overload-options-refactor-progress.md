# Overload Options Refactor — Progress Tracker

**Done — executed as Phase 4 of `../../02-forge/03-quality-roadmap/` (branch `feature/query-options`, 2026-12-04); results in `../../02-forge/03-quality-roadmap/0030-quality-roadmap-progress.md`.**
The decisions recorded under "Decisions taken before implementation" below were written
before the code, as §2 of the plan requires. The sections after them are the historical
state as of 2026-10-26 and are kept unchanged.


---

## Decisions taken before implementation (2026-12-04)

Owner approval: quality roadmap Phases 0–4 (autonomous). These choices refine the
playbook; each deviation from it is marked and reasoned so a reviewer can overturn it.

1. **`Predicate` becomes `Expression<Func<TEntity, bool>>`** on `QueryOptions<TEntity>` and is
   composed into the `IQueryable` before `Skip`/`Take`, so it runs in SQL (plan §2 asked for
   an explicit choice). Source-compatible for lambda call sites; callers passing a stored
   `Func<,>` must change. The Phase 1 count-while-yielding workaround is removed.
2. **One options record everywhere on the entity side (playbook Option A):**
   `AsQueryable`, `GetOneAsync`, `UpdateAsync`, `DeleteAsync` and `DeleteHookAsync` take
   `QueryOptions<TEntity>? options` instead of `bool includeRelatedEntities`. `softDelete`
   stays a named bool. Each member documents which properties it reads (`GetOneAsync`:
   `IncludeRelatedEntities`, `AsNoTracking`; `UpdateAsync`: `IncludeRelatedEntities`;
   `DeleteAsync`: passed to the hook only, as before).
3. **`AsQueryable(options)` composes the whole record** (include, tracking, `LastUpdated`,
   `Predicate`, `Query`, `OrderBy`, `Skip`, `Count`). `GetAllAsync` = `AsQueryable` plus the
   default `LastUpdated`-descending order (applied only when neither `OrderBy` nor `Query`
   is given) plus `GetHookAsync`, streamed.
4. **Deviation — no separate `DbQueryOptions<TEntity, TDataType>`.** The playbook's record
   carried a `Map = null!` delegate; the provider already owns `Map`, and a second record
   would duplicate every `QueryOptions` property. Instead `QueryOptions<TEntity>` gains
   `Query` (`Func<IQueryable<TEntity>, IQueryable<TEntity>>?`), `Skip` and `AsNoTracking`,
   and `IDbProvider.ExecuteQueryAsync(QueryOptions<TEntity> options, …)` streams
   `EntityTable.GetAllAsync(options)` through `Map`.
5. **`AsNoTracking` defaults to `false`** (deviation from the plan's `true`): `true` would
   silently stop persisting changes for callers that read through `GetAllAsync`, mutate and
   save. Callers opt in. Write paths (`UpdateAsync`) always track.
6. **Data-type side:** new `DataQueryOptions<TDataType>(Predicate, Query)` in
   `Xpleria.BitFlow.Abstractions`; `IReadOnlyDataProvider` has one
   `ExecuteQueryAsync(DataQueryOptions<TDataType>? options = null, …)` and no `WhereAsync`.
   The entity-side `ExecuteQueryAsync` takes its options **without** a default, so
   `provider.ExecuteQueryAsync()` is never ambiguous.
7. **In-memory paths on `DbProvider`:** the data-type `ExecuteQueryAsync` cannot reach SQL
   (it filters mapped DTOs). It now streams when only `Predicate` is set and buffers only
   when a `Query` delegate needs the whole sequence; both are documented as in-memory, with
   the entity-side overload as the SQL path. Removing it would break the
   `IReadOnlyDataProvider` contract every provider shares.
8. **`MemoryReadOnlyDataProvider.ExecuteQueryAsync` materialises inside the state lock**
   (the delegate's lazy result was enumerated after the lock was released).

---

## Critical context before updating this table — mismatch resolved

A previous pass of this tracker was written while `docs/agent-docs-consolidation`
did not yet contain the async-top-to-bottom migration, so every line number and
"current state" row had to be sourced via `git show origin/<branch>:<path>` instead
of the live checkout.

That mismatch is now resolved: `git merge-base --is-ancestor
origin/feature/async-top-to-bottom HEAD` → `YES`, and the design `0010-overload-options-refactor-playbook.md`
targets is directly present in this branch's working tree:

- `ExecuteQueryAsync`/`WhereAsync` methods exist (async, `IAsyncEnumerable<T>`-returning).
- `includeRelatedEntities` parameters exist on `AsQueryable`/`DeleteAsync`/`GetOneAsync`/`UpdateAsync`.
- `QueryOptions<TEntity>` exists at `src/Xpleria.BitFlow.EFCore.Abstractions/Config/QueryOptions`1.cs`.
- The pre-async `GetMultiple` 8-overload family is gone from `EntityTable`3.cs` — the `GetAll`/`GetMultiple` collapse (source doc §2.1) has already happened.

The status table and all line numbers below are now sourced directly from this
branch's live checked-out tree (plain file reads, not `git show`). See `0020-overload-options-refactor-plan.md`
§0 for the same confirmation.

---

## Status table — §4 acceptance criteria (reviewer claims a/b/c)

| Claim | Criterion | State on `docs/agent-docs-consolidation` (live checked-out tree) |
|---|---|---|
| **(a)** "just forward to each other" — no forwarding overloads | No overload exists that only delegates to another with different defaults | ⚠️ **Partially false.** `GetAll`/`GetMultiple` collapse holds (single `GetAllAsync(QueryOptions?, ct)`, confirmed `IEntityTable`2.cs:59`). `DbProvider`6.cs` still has 2× `ExecuteQueryAsync` (lines 66, 84) + 2× `WhereAsync` (lines 122, 135); `MemoryReadOnlyDataProvider`5.cs` still has 1× each (lines 77, 110). Not collapsed — §3.1/R1/R3 open. |
| **(b)** "easier to extend later without another overload" | Adding a filter touches only the options record + one method body, not a new signature | ⚠️ Holds for `GetAllAsync`'s `QueryOptions<TEntity>` (5 properties: `Count`, `LastUpdated`, `Predicate`, `OrderBy`, `IncludeRelatedEntities`). Does not yet hold for `ExecuteQueryAsync`/`WhereAsync` (no options record exists for them — §3.1 open) or for `includeRelatedEntities` on `AsQueryable`/`DeleteAsync`/`GetOneAsync`/`UpdateAsync` (still bare bools — §3.2 open). |
| **(c)** "reads far better at call sites" | No unexplained positional bools for query shaping | ❌ `AsQueryable(bool includeRelatedEntities)`, `DeleteAsync(..., bool includeRelatedEntities, ...)`, `GetOneAsync(..., bool includeRelatedEntities, ...)`, `UpdateAsync(..., bool includeRelatedEntities, ...)` all still take a bare bool (`IEntityTable`2.cs:41,46,53,71`). |

**Overall:** none of (a)/(b)/(c) can be marked resolved yet. The `GetAll`/`GetMultiple`
family specifically is resolved (as the source doc's §2.1 says), but the three
remaining work items (R1/R2/R3) are not.

---

## Verification commands

Run these directly against the checked-out tree (plain paths — `git show` is no
longer needed now that this branch contains the async migration):

```bash
# Confirm this branch contains the async/QueryOptions design (should print YES):
git merge-base --is-ancestor origin/feature/async-top-to-bottom HEAD && echo YES || echo NO

# R1 + R3 — ExecuteQueryAsync/WhereAsync overload count:
grep -rn "ExecuteQueryAsync\|WhereAsync" --include=*.cs \
  src/Xpleria.BitFlow.EFCore/Providers/DbProvider*.cs \
  src/Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider*.cs

# R2 — includeRelatedEntities bool threading:
grep -n "includeRelatedEntities" src/Xpleria.BitFlow.EFCore/EntityTable*.cs

# §3.3 — confirm the dead Query(bool) helper claim (expected: NO MATCH — item is stale):
grep -n "private IQueryable<TEntity> Query" "src/Xpleria.BitFlow.EFCore/EntityTable\`3.cs"

# §5 — Predicate/Skip/AsNoTracking/OrderBy-default/ToUniversalTime checks against the
# GetAllAsync implementation:
sed -n '96,123p' "src/Xpleria.BitFlow.EFCore/EntityTable\`3.cs"

# QueryOptions<TEntity> shape:
cat "src/Xpleria.BitFlow.EFCore.Abstractions/Config/QueryOptions\`1.cs"

# Version / changelog state:
grep -n "Version" build/common.prod.props
find . -maxdepth 1 -iname "CHANGELOG*"
head -20 CHANGELOG.md
```

---

## §5 "Known QueryOptions limitations" sub-items — verified status

Checked against the live checked-out `src/Xpleria.BitFlow.EFCore/EntityTable`3.cs`:

| # | Sub-item | Verified state |
|---|---|---|
| 1 | Predicate applied in-memory, not SQL | ❌ **Still open.** `GetAllAsync` line 117: `if (options.Predicate is null \|\| options.Predicate(entity))` runs inside the `await foreach` over an already-materializing `AsAsyncEnumerable()` stream (lines 115-121), after `Take` (lines 110-113) has already been applied. See `0020-overload-options-refactor-plan.md` §2 for the fix and the associated **behaviour change**. |
| 2 | No `Skip`/paging | ❌ **Still open.** `Count` maps only to `.Take(options.Count)` (lines 110-113); no `Skip` call exists in the method or the record. |
| 3 | `OrderBy` defaults to `LastUpdated` descending, undocumented as a behavioural default | ❌ **Still open.** Line 104: `query.OrderByDescending(entity => entity.LastUpdated)` applied whenever `options.OrderBy` is null. No XML-doc note on `QueryOptions<TEntity>.OrderBy` calls this default out. |
| 4 | `LastUpdated` calls `.ToUniversalTime()`, round-trip assumption undocumented | ❌ **Still open** (informational, not a bug per the source doc). Line 107: `entity.LastUpdated > lastUpdated.ToUniversalTime()`. |
| 5 | No `AsNoTracking` | ❌ **Still open.** No `.AsNoTracking()` call anywhere in `AsQueryable` (line 62-66) or `GetAllAsync`. |

All five sub-items from the source doc's §5 are confirmed still outstanding on this
branch's live checked-out tree.

---

## Behaviour changes to call out in the changelog (non-pure-refactor items)

**⚠️ Flagged explicitly, not folded into general "refactor" changelog language:**

1. **`Predicate` moves from post-`Take` client-side filtering to pre-`Take`
   client-side filtering composed into the `IQueryable` chain.** (§2 / §5.1 of
   `0020-overload-options-refactor-plan.md`.) This is **not a pure refactor**:
   - Today: entities are ordered → `LastUpdated`-filtered → **`Take(Count)`** →
     streamed → **then** filtered by `Predicate`. A caller combining `Count` and
     `Predicate` can get *fewer than `Count`* results today, silently.
   - After the fix: entities are ordered → `LastUpdated`-filtered → **`Predicate`
     composed in** → `Take(Count)`. The same caller will now reliably get up to
     `Count` results that *also* satisfy `Predicate` — a different, and more
     correct, result set, but a **behavioural change for any caller currently
     relying on (or working around) the old under-counting**.
   - The source doc already flags this at its §5.1 ("That is the fix, but it is not
     a pure refactor and must be called out in the changelog"). Repeating it here so
     it is visible in the progress tracker as well as buried in the design doc's
     prose.
2. **`AsNoTracking` default (if added as `true` per `0020-overload-options-refactor-plan.md` §5) changes EF
   change-tracking behaviour for any existing caller that read an entity via
   `GetAllAsync`/`AsQueryable` and then mutated and saved it without going through
   `UpdateAsync`.** Such a caller currently gets a tracked entity; after this change
   it would not, and the mutation would silently not persist. Needs an explicit
   changelog bullet, not just "added `AsNoTracking` support."
3. **`includeRelatedEntities` bool → `QueryOptions`/options-record replacement is a
   breaking signature change** on `IEntityTable`2` (§3.2 of `0020-overload-options-refactor-plan.md`) — public
   package surface, same breaking-change class as the async migration itself.
4. **`ExecuteQueryAsync`/`WhereAsync` collapse is a breaking signature change** on
   `IDbProvider`2`, `IDbProvider`3`, and `IReadOnlyDataProvider`2` (§4 of `0020-overload-options-refactor-plan.md`)
   — also public package surface.

Items 3 and 4 are "breaking but mechanical" (callers need to change call sites, but
the result is the same once updated). Items 1 and 2 are the ones where the *result*
of calling the API can differ even after the caller updates its call site — these
are the ones most likely to need a migration note beyond "update your method names."
