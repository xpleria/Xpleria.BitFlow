# 04 — Data Provider Model

**Status: stub — not yet written.** See `docs/README.md`'s recommended-structure
table for how this folder's status should be kept current.

## Planned scope

- The core abstractions: `IBaseModel`, `IDataModel<TKey>`, `IDataProvider<TKey,
  TDataType>`, `IReadOnlyDataProvider<TKey, TDataType>`.
- `QueryOptions<TEntity>` and how `EntityTable.GetAllAsync` composes it
  (`OrderBy` → `LastUpdated` filter → `Predicate` → `Take`) — the exact current
  composition order, since it has a documented behaviour-change pending in
  `agent-docs/02-forge/02-overload-options-refactor/0020-overload-options-refactor-plan.md` §2.
- The EF Core soft-delete global query filter (`HasQueryFilter(e => !e.IsDeleted)`)
  and where `IgnoreQueryFilters()` is used instead.
- **Current, not target**: the still-open overload families
  (`ExecuteQueryAsync`/`WhereAsync`, the `includeRelatedEntities` bare bool) are
  documented here as what exists today, with a link to
  `agent-docs/02-forge/02-overload-options-refactor/` for the staged collapse — this folder does
  not restate that plan.

## Read order

Read after `02-async-implementation` (the CRUD methods described here are the async
methods that topic traces) and `03-dependency-injection`.
