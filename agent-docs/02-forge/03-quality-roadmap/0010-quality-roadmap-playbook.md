# Quality Roadmap — Playbook

**Status: approved by the owner 2026-12-04; Phases 0–4 approved for autonomous execution.**
Frozen once work started. Running state lives in `0030-quality-roadmap-progress.md`.

This is the design record for the quality pass that followed the 2026-12-04 project
assessment. It records what the assessment found (each item verified by build, test run,
coverage run or a throwaway probe against real SQLite — not by reading), the owner's
rulings, and the phase order.

---

## 1. Assessment findings (2026-12-04, `master` @ `e8209af`)

### Build / CI

| ID | Finding | Evidence |
| --- | --- | --- |
| B1 | Default `dotnet build -c Release` fails: `NU1903`/`NU1902` on transitive `System.Security.Cryptography.Pkcs` 9.0.11 (GHSA-846f-f764-76mx, high) via `Microsoft.Data.SqlClient` 6.1.6 on `EFCore.SqlServer` net10.0. `TreatWarningsAsErrors` promotes it. | Release build log |
| B2 | Pipeline image `sdk:8.0` cannot build the net9.0/net10.0 targets. | `bitbucket-pipelines.yml` |
| B3 | Lint step inspects `HelloProject.sln` (template leftover). | same |
| B4 | `src/`/`test/` `Directory.build.props`/`.targets` (lowercase `b`) are not auto-imported on a case-sensitive filesystem. | `git ls-files` |
| B5 | Project files tracked as `Xpleria.BitFLow.*.csproj` while `.slnx` and every `ProjectReference` say `Xpleria.BitFlow.*` — unresolvable on Linux. | `git ls-files '*.csproj'` |
| B6 | Every pipeline run since #18 is `HALTED` with `pipeline_step_halted_reason_allowance_exceeded` — the workspace is out of build minutes, so no run has executed. | Bitbucket pipelines API |

Correction to the assessment as first reported: the package version is **not** stale.
`build/common.prod.props` said `0.1.0`, but every `.csproj` overrode it with `0.2.0`, so
packages were already `0.2.0`. Phase 0 centralises the version instead.

### Correctness (each reproduced against real SQLite)

| ID | Finding | Probe result |
| --- | --- | --- |
| C1 | `EntityTable.GetAllAsync` applies `Take(Count)` **before** the `Predicate` filter. | `Count=3`, predicate matching 5 of 10 rows → returned **1**. |
| C2 | `EntityTable.UpdateAsync` with the default `UpdateHookAsync` never copies the incoming values onto the tracked entity, yet reports success; `DbProvider.UpdateInternalAsync` then notifies receivers with values that were never stored. The existing test passes only because it mutates the already-tracked instance. | Detached update `Name="CHANGED"` → `SaveChanges=1`, stored `Name='even'`. |
| C3 | `EntityTable.SaveChangesAsync` swallows `DbUpdateException`/`DbUpdateConcurrencyException` and returns 0; `DbProvider.AddInternalAsync` turns that into a bare `ApplicationException`, losing the cause. | Read + `DbProvider` 0 % covered |
| C4 | `DbProvider.DeleteInternalAsync` always hard-deletes (`softDelete: false`), although `EntityTable` supports and defaults to soft delete. | Read |
| C5 | `DbProvider.ExecuteQueryAsync(Func<IEnumerable<T>,…>)` and `WhereAsync(Func<TEntity,bool>)` materialise / scan the whole table in memory; `QueryOptions.Predicate` is a `Func`, so it can never reach SQL. | Read |

### Tests

Line coverage 44 %, branch 39 % (net10.0, coverlet). `DbProvider` (all arities),
`FileDataProvider`, `GenericMemoryDataProvider` and the EF Core DI extensions are at 0 %.
No test exercises the PostgreSQL / MySQL / SQL Server packages.

### TypeScript client

No `package.json`/`tsconfig`; `base-data.service.ts` imports `./hub.service`, which does not
exist; no SignalR hub exists on the .NET side. Out of scope for Phases 0–4 (Phase 5 decision).

---

## 2. Owner rulings

- **Target frameworks (2026-12-04):** do not drop support for older .NET versions as a
  library. Explicit targets are **LTS only**; non-LTS runtimes are served by the nearest
  lower LTS asset (net7 → net6, net9 → net8, net11 → net10). Library target set becomes
  `net6.0;net8.0;net10.0`.
- **Phases 0–4 approved for autonomous execution.** Phases 5 (real-time sync / TS client
  decision) and 6 (release) wait for the owner.

## 3. Decisions taken during execution (recorded so a reviewer can overturn them)

- **C2:** the default `UpdateHookAsync` copies scalar values
  (`Entry(tracked).CurrentValues.SetValues(incoming)`) and returns `true`. Overriding the
  hook keeps full control; an override that returns `true` without copying keeps the old
  (no-copy) behaviour.
- **C3:** `SaveChangesAsync` logs and **rethrows** EF update exceptions instead of
  returning 0. Behavioural change — declared in the changelog.
- **C4:** `DbProvider` deletes softly when the entity table reports soft delete as enabled
  (`ITableConfig.SoftDelete`, default `false` so existing callers keep hard delete). See
  the progress file for the final shape.

## 4. Phases

| Phase | Scope | Gate |
| --- | --- | --- |
| 0 | B1–B5 fixed, pipeline rewritten, version centralised, stale Lamar status corrected and the Lamar topic woven into `01-lore/`. | Release build green on Windows **and** in `mcr.microsoft.com/dotnet/sdk:10.0` (local Docker run of the pipeline step, because of B6). |
| 1 | C1–C4, each with a regression test seen failing first. | Same gate; each new test red against the old code. |
| 2 | LTS-only explicit targets (`net6.0;net8.0;net10.0`), Central Package Management, current per-TFM package versions, StyleCop stable, test stack upgrade, drop `System.Drawing.Common`. | Same gate; `dotnet list package --vulnerable` empty. |
| 3 | Tests for `DbProvider`, `FileDataProvider`, `GenericMemoryDataProvider`, DI extensions. Target ≥ 75 % line coverage on `Xpleria.BitFlow` and `Xpleria.BitFlow.EFCore`. | Coverage report. |
| 4 | Overload-options refactor (`../../01-lore/04-overload-options-refactor/`), `Expression` predicates (C5), removal of the in-memory `DbProvider` query paths. | Same gate. |
| 5 | Real-time sync: ship a SignalR package + buildable TS client, or remove the claim. | Owner decision. |
| 6 | Release automation, SourceLink, docs stubs, 0.3.0. | Owner decision. |
