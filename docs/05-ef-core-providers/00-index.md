# 05 — EF Core Providers

**Status: stub — not yet written.** See `docs/README.md`'s recommended-structure
table for how this folder's status should be kept current.

## Planned scope

- The four `IDbSelector` implementations (`SqliteSelector`, `MySqlSelector`,
  `PostgreSqlSelector`, `SqlServerSelector`) and what each actually configures on a
  `DbContextOptionsBuilder`.
- Why these stay synchronous: pure options-builder composition, no actual I/O at the
  point `SelectDatabase` runs (verified claim from `agent-docs/01-lore/02-async-migration/0010-async-migration-playbook.md` §6 to
  be re-confirmed against live source when this folder is written, not copied as-is).
- `ServiceCollectionServiceExtensions.AddDbContext<TDbContext, TDbConfig, TDbSelector>`
  — DI registration shape, confirmed not to need async conversion itself.

## Read order

Read after `04-data-provider-model` — these providers are concrete backends for the
abstractions that topic documents.
