# Quality Roadmap — Plan

Staged checkboxes for `0010-quality-roadmap-playbook.md` §4. One branch and one pull
request per phase, merged into `master` with a merge commit. Tick an item only after
its verification ran; record the evidence in `0030-quality-roadmap-progress.md`.

## Phase 0 — build and CI repair (`chore/build-ci-repair`)

- [x] Commit the pending `AGENTS.md` move and `.ref/` ignore rules.
- [x] B4: `git mv` `src/`/`test/` `Directory.build.*` → `Directory.Build.*`; update `.slnx`.
- [x] B5: `git mv` every `Xpleria.BitFLow.*.csproj` → `Xpleria.BitFlow.*.csproj`.
- [x] B1: `Microsoft.Data.SqlClient` 6.1.6 → 6.1.8 on net10.0 (pulls patched `Pkcs` 9.0.21).
- [x] Version: single `<Version>0.2.0</Version>` in `build/common.prod.props`; per-project overrides removed.
- [x] B2/B3: pipeline on `sdk:10.0`, net8 runtime installed for the net8.0 test run, JUnit
      results under `test-results/`, inspection step pointed at `Xpleria.BitFlow.slnx`.
- [x] Docs: Lamar topic moved to `01-lore/03-lamar-decoupling/`; stale "not done" claims corrected.
- [x] Gate: Windows Release build + tests; Linux (`sdk:10.0` container) pipeline step.

## Phase 1 — correctness (`fix/entity-table-correctness`)

- [x] C1 regression test (red) → fix → green.
- [x] C2 regression test (red) → fix → green (EntityTable and DbProvider level).
- [x] C3 regression test (red) → fix → green.
- [x] C4 regression test (red) → `ITableConfig.SoftDelete` → green.
- [x] CHANGELOG `[Unreleased]` entries for each behavioural change.
- [x] Gate.

## Phase 2 — frameworks and dependencies (`chore/lts-targets-and-cpm`)

- [x] Library TFMs `net6.0;net8.0;net10.0`; providers keep `net8.0;net10.0`.
- [x] `Directory.Packages.props` (CPM) with per-TFM conditional versions; no `Version=` in any `.csproj`.
- [x] Current patch of each package per TFM major; StyleCop 1.2 beta → stable; drop `System.Drawing.Common`.
- [x] Test stack upgrade.
- [x] Gate + `dotnet list package --vulnerable --include-transitive` empty.

## Phase 3 — coverage (`test/provider-coverage`)

- [x] `DbProvider` end-to-end against SQLite (add, add range, get, get all, update, delete, receivers, state provider).
- [x] `FileDataProvider`, `GenericMemoryDataProvider`, EF Core DI extensions.
- [x] Gate + coverage ≥ 75 % lines on `Xpleria.BitFlow` and `Xpleria.BitFlow.EFCore`.

## Phase 4 — query API (`feature/query-options`)

- [x] Execute `../../01-lore/04-overload-options-refactor/` plan.
- [x] `QueryOptions.Predicate` → `Expression<Func<TEntity,bool>>`, composed into SQL.
- [x] Remove the in-memory `DbProvider` query paths (or route them through SQL). *Entity-side `WhereAsync` removed (SQL via `QueryOptions`); the data-model `ExecuteQueryAsync` stays in memory by necessity — see progress.*
- [x] CHANGELOG breaking-change entries; gate.
