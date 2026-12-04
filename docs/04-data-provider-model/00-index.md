# 04 — Data Provider Model

**Status: current** (written with quality-roadmap Phase 4, 2026-12-04). Describes the
query surface after the overload-options refactor
(`agent-docs/02-forge/02-overload-options-refactor/`).

## Two levels: data models and entities

| Level | Type | Where the query runs |
| --- | --- | --- |
| Data model (`TDataType`, an `IDataModel<TKey>`) | `IReadOnlyDataProvider<TKey, TDataType>` / `IDataProvider<TKey, TDataType>` | In memory, over data models. |
| Entity (`TEntity`, an `IEntity<TKey>`) | `IEntityTable<TKey, TEntity>`, `IDbProvider<TKey, TDataType, TEntity>` | In the database (EF Core translates it). |

`DbProvider` sits on both: it implements the data-model interface for every caller that
only knows `IDataProvider`, and adds the entity-level overload for callers that can name
the entity type.

## Data-model queries — `DataQueryOptions<TDataType>`

```csharp
IAsyncEnumerable<TDataType> ExecuteQueryAsync(DataQueryOptions<TDataType>? options = null, CancellationToken ct = default);
```

`DataQueryOptions(Predicate, Query)`: `Predicate` (`Func<TDataType, bool>`) filters each
model, then `Query` (`Func<IEnumerable<T>, IEnumerable<T>>`) runs over the filtered
sequence (ordering, grouping, paging). `null` options return every model.

- `MemoryReadOnlyDataProvider` runs both inside the state-provider gate and materialises
  the result before releasing it, so a lazy `Query` never reads the store unguarded.
- `DbProvider` maps every entity and filters in memory. With only `Predicate` it streams;
  a `Query` needs the whole sequence and buffers it. For large tables use the entity level.

## Entity queries — `QueryOptions<TEntity>`

```csharp
public sealed record QueryOptions<TEntity>(
    int Count = 0, DateTime? LastUpdated = null,
    Expression<Func<TEntity, bool>>? Predicate = null,
    Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? OrderBy = null,
    bool IncludeRelatedEntities = false, int Skip = 0, bool AsNoTracking = false,
    Func<IQueryable<TEntity>, IQueryable<TEntity>>? Query = null);
```

Composition order (`EntityTable.Compose`), all on one `IQueryable`:

1. `IncludeRelatedEntities` → the table's `Include` override.
2. `AsNoTracking`.
3. `LastUpdated` → `e.LastUpdated > lastUpdated.ToUniversalTime()`.
4. `Predicate` → `Where` (an expression, so SQL).
5. `Query` → free-form composition.
6. `OrderBy`; when neither `OrderBy` nor `Query` is set, `GetAllAsync` orders by
   `LastUpdated` descending. `AsQueryable` adds no default order.
7. `Skip`, then `Count` (`Take`). `0` means none.

Which members read what:

| Member | Reads |
| --- | --- |
| `IEntityTable.AsQueryable(options)` | everything; no default order; not executed |
| `IEntityTable.GetAllAsync(options)` | everything + default order; runs the get hook per entity |
| `IDbProvider.ExecuteQueryAsync(QueryOptions<TEntity>)` | as `GetAllAsync`, then `Map`; options required |
| `IEntityTable.GetOneAsync(id, options)` | `IncludeRelatedEntities`, `AsNoTracking` |
| `IEntityTable.UpdateAsync(entity, options)` | `IncludeRelatedEntities` (the stored entity is always tracked) |
| `IEntityTable.DeleteAsync(id, softDelete, options)` | none; passed to `DeleteHookAsync` |

`AsNoTracking` defaults to `false`: reading, mutating and saving keeps working. Set it for
read-only listings.

## Soft delete

`ModelBuilderExtension` adds a global query filter `!e.IsDeleted` to every `IEntity`
type, so soft-deleted rows are invisible to every query above. `EntityTable.DeleteAsync`
looks the row up with `IgnoreQueryFilters()` so an already soft-deleted row can still be
hard-deleted. `DbProvider.DeleteAsync` soft-deletes only when `ITableConfig.SoftDelete` is
`true` (default: hard delete).

## Read order

Read after `02-async-implementation` (the CRUD methods described here are the async
methods that topic traces) and `03-dependency-injection`.
