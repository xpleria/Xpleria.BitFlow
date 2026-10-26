# agent-docs

Working notes and plans for AI agents operating on Xpleria.BitFlow. Flat `agent-docs/`
layout for phase-based migration work, matching the sibling convention in
`Xpleria.LightFrame` (multi-phase library migrations: playbooks, progress notes,
a `lore/` history, no deep numeric-prefix nesting).

## Layout

- **`lore/`** — finished/superseded planning documents, kept verbatim for history.
  Nothing in here describes outstanding work; see each file's own status note.
- **`lamar-decoupling/`** — active: removing the `Lamar.IContainer` dependency from
  the core library in favor of `Microsoft.Extensions.DependencyInjection` abstractions.
  **Not done** — see `lamar-decoupling/LAMAR_DECOUPLING_PLAYBOOK.md`.
- **`overload-options-refactor/`** — active: collapsing remaining overload families
  (`ExecuteQueryAsync`/`WhereAsync`, the `includeRelatedEntities` bool) onto options
  records. **Not done** — see `overload-options-refactor/OVERLOAD_OPTIONS_REFACTOR.md`.

## Status as of 2026-10-26 (verified against source, not assumed from the docs)

| Topic | Source doc | State |
| --- | --- | --- |
| Async-top-to-bottom migration | `lore/ASYNC_MIGRATION_PLAYBOOK.md` | ✅ Done — shipped as CHANGELOG 0.2.0. Hooks are `*Async`, `HasQueryFilter` soft-delete filter exists, analyzers (`CA2007`/`CA1849`/`VSTHRD*`) enabled in `build/common.props`, SQLite integration test exists. |
| Async migration audit | `lore/ASYNC_MIGRATION_PENDING_WORK.md` | ✅ Superseded — the gaps it found (hooks, query filter, analyzers, tests) are all closed per the grep above. Its one still-open item (`ExecuteQueryAsync`/`WhereAsync` overload reconciliation) lives on in `overload-options-refactor/`, not here. |
| Original overhaul brainstorm | `lore/overhaul.md` | ✅ Superseded — this 9-point list is what spawned the async playbook, the Lamar playbook, and the overload refactor doc. Read those for current status of each point rather than this file. |
| Lamar → `IServiceProvider` decoupling | `lamar-decoupling/LAMAR_DECOUPLING_PLAYBOOK.md` | ❌ **Not done.** `grep -rln "Lamar\|IContainer" src/` still hits 11 production files (`ReadOnlyDataProvider`4.cs`, `StateProvider`1.cs`, `ReadOnlyStateProvider`1.cs`, `AddQueueProcessor`4.cs`, `EntityTable`3.cs`, `DbProvider`6.cs`, and 5 pass-through provider files). |
| Overload-explosion → options objects | `overload-options-refactor/OVERLOAD_OPTIONS_REFACTOR.md` | ⚠️ **Partially done.** `GetAll`/`GetMultiple` collapse (the item the reviewer originally flagged) is done. `ExecuteQueryAsync`/`WhereAsync` (4+2 overloads) and the `includeRelatedEntities` bool threading are still present — not collapsed. |

Re-verify with the grep commands cited in each topic folder's own doc before trusting
this table on a later date; it is a snapshot, not a live view.
