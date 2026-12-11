# Quality Roadmap — Progress

Running status for `0020-quality-roadmap-plan.md`. Each row records the command that
verified it and its result. Bitbucket cannot run pipelines right now (finding B6:
build-minute allowance exceeded), so the Linux gate is the pipeline's own `Build and
Test` step script executed in its image (`mcr.microsoft.com/dotnet/sdk:10.0`) with
Docker, against a copy of the tracked + untracked-not-ignored tree.

## Phase 0 — build and CI repair

**Status: done** (branch `chore/build-ci-repair`).

| Item | Result |
| --- | --- |
| Pending `AGENTS.md` move + `.ref/` rules | Committed as-is (`6d37027`). |
| B4 `Directory.Build.*` casing | `git mv` in `src/` and `test/`; `.slnx` updated. |
| B5 `.csproj` casing | 9 files renamed `Xpleria.BitFLow.*` → `Xpleria.BitFlow.*`; `git ls-files '*BitFLow*'` → none. |
| B1 `Pkcs` advisory | `Microsoft.Data.SqlClient` 6.1.6 → 6.1.8 (net10.0) resolves `System.Security.Cryptography.Pkcs` 9.0.21; `dotnet nuget why` confirms; restore has no `NU190x`. |
| Version | One `<Version>0.2.0</Version>` in `build/common.prod.props`; 9 per-project overrides removed. Package version unchanged (was already 0.2.0 via the overrides). |
| B2/B3 pipeline | `sdk:10.0` image; net8 runtime installed for the net8.0 test target; JUnit results to `test-results/` via `JunitXml.TestLogger` 8.1.0; ReSharper inspection pointed at `Xpleria.BitFlow.slnx`. |
| Docs drift | Lamar topic moved to `01-lore/03-lamar-decoupling/` with a progress update; stale "not done" claims corrected in `agent-docs/README.md`, `02-forge/00-index.md`, `01-lore/00-index.md`, `docs/README.md`, `docs/03`, `docs/08`, `docs/01`, `AGENTS.md`, root `README.md`. |
| Gate — Windows | Clean `bin`/`obj`, `dotnet build -c Release` → 0 warnings, 0 errors; `dotnet test -c Release` → 21/21 net8.0, 21/21 net10.0. |
| Gate — Linux | Pipeline `Build and Test` step in `sdk:10.0`: build 0 warnings / 0 errors; tests 21/21 net8.0, 21/21 net10.0; two JUnit files written. `Inspect the code` step in the same image: ReSharper `inspectcode` on `Xpleria.BitFlow.slnx` completes and writes its report (the step reports, it does not fail on findings). |

## Phase 1 — correctness

**Status: done** (branch `fix/entity-table-correctness`). Tests in
`test/Xpleria.BitFlow.UnitTests/EntityTableCorrectnessTests.cs`, against real SQLite.

| Finding | Test(s) | Red before the fix | Fix |
| --- | --- | --- | --- |
| C1 | `GetAllAsync_WithCountAndPredicate_ReturnsCountMatchingEntities` | `result.Count` 1, expected 3 | `EntityTable.GetAllAsync`: `Take` only when there is no predicate; otherwise count matches while yielding. |
| C2 | `UpdateAsync_WithDetachedEntity_PersistsIncomingValues`, `DbProvider_UpdateAsync_StoresTheValuesItNotifies` | stored `Name` stayed `"before"` | Default `UpdateHookAsync` copies scalar values with `Entry(tracked).CurrentValues.SetValues(incoming)`. |
| C3 | `SaveChangesAsync_WhenTheDatabaseRejectsTheWrite_Throws`, `DbProvider_AddAsync_WhenTheDatabaseRejectsTheWrite_ThrowsTheDatabaseException` | no exception / `ApplicationException` | `SaveChangesAsync` logs and rethrows `DbUpdateException`. |
| C4 | `DbProvider_DeleteAsync_WithSoftDeleteTable_MarksTheRowDeleted` (+ guard `…_ByDefault_RemovesTheRow`, green before and after) | row removed (`Sequence contains no elements`) | `ITableConfig.SoftDelete` (default-interface member, `false`), `TableConfig(..., softDelete)`, `DbProvider.DeleteInternalAsync` passes it through. |

Red run: the six new defect tests failed on the unfixed code (`dotnet test -f net10.0 --filter
FullyQualifiedName~EntityTableCorrectnessTests` → 6 failed, 1 passed) after only the
`SoftDelete` API surface had been added so the file compiled.

Gate: clean Windows Release build 0/0; tests 28/28 on net8.0 and net10.0; Linux pipeline step
in `sdk:10.0` 0/0, 28/28 on both. `CHANGELOG.md` `[Unreleased]` lists both behavioural changes.

## Phase 2 — frameworks and dependencies

**Status: done** (branch `chore/lts-targets-and-cpm`).

| Item | Result |
| --- | --- |
| LTS-only targets | `build/common.prod.props` → `net6.0;net8.0;net10.0`. Packed `.nupkg`s contain `lib/net6.0`, `lib/net8.0`, `lib/net10.0`. A throwaway `net7.0;net9.0` consumer built against `outputs/packages` resolved `lib/net6.0` (net7.0) and `lib/net8.0` (net9.0), 0 warnings. |
| CPM | `Directory.Packages.props`, framework bands as conditional `ItemGroup`s; `grep 'Version=' src/*/*.csproj test/*/*.csproj` → none; `*PkgVer` properties removed from `build/*.props`. `global.json` (SDK 10.0.100, latestFeature). |
| Versions | Latest patch per band from the NuGet flat-container API (EF Core 6.0.36 / 8.0.34 / 10.0.15; MySql.EFCore 8.0.31 / 10.0.12; Npgsql.EFCore 8.0.11 / 10.0.4). Extensions abstractions kept at `x.0.0` floors (deliberate — library consumers choose the patch). |
| Pins | Removed every pin, restored, listed vulnerable+transitive: only `SQLitePCLRaw.lib.e_sqlite3` 2.1.2 (net6.0 band, GHSA-2m69-gcr7-jv3q high) reappeared. Kept that pin, dropped `System.Drawing.Common` (not in the MySql graph at all), `Npgsql`, `Microsoft.Data.SqlClient`, `Azure.Identity`, `Microsoft.Identity.Client`, `System.IdentityModel.Tokens.Jwt`. Final `dotnet list package --vulnerable --include-transitive` → no vulnerable packages in any project. |
| Analyzers | StyleCop 1.2.0-beta.556 → 1.3.180 stable surfaced 21 real findings: SA1413 (1, generator), SA1600 on `QueryOptions` positional parameters, SA1611 on primary-constructor parameters of `EntityTable`/`DbProvider`, SA1315 parameter-name drift. All fixed in code, none suppressed. |
| Test stack | Microsoft.NET.Test.Sdk 18.12.0, xunit 2.9.3, runner 3.1.5, Shouldly 4.3.0, ReportGenerator 5.6.2. |
| Docs | `docs/07-build-and-versioning/` written (was a stub); README target list; CHANGELOG. |
| Gate | Clean Windows Release build 0/0; tests 28/28 on net8.0 and net10.0; Linux pipeline step 0/0, 28/28 on both. |

Not changed, on purpose: `Microsoft.VisualStudio.Threading.Analyzers` stays on 17.14.15 and
`Microsoft.CodeAnalysis.CSharp` (generator host) on 4.14.0 — the generator must load in the
compiler of whoever builds the repo; xunit stays on v2 (v3 migration is its own change,
the v2 packages are marked legacy, not vulnerable). `Moq` stays on 4.20.72.

## Phase 3 — coverage

**Status: done** (branch `test/provider-coverage`). Tests written by a subagent against
the existing API (no `src/` edits), then reviewed, the two defects they exposed fixed here,
and the gate re-run here.

| Assembly (net10.0, coverlet) | Before | After |
| --- | --- | --- |
| `Xpleria.BitFlow` | 250/473 lines = 52.9 % (branch 48.0 %) | 436/476 = **91.6 %** (branch 85.6 %) |
| `Xpleria.BitFlow.EFCore` | 134/245 = 54.7 % (branch 45.9 %) | 237/245 = **96.7 %** (branch 88.3 %) |

Per class: `FileDataProvider` 0 → 108/110, `GenericMemoryDataProvider` 0 → 52/52,
`DbProvider` 52 → 95/95, `EntityTable` 57 → 75/80, EF Core DI extensions 0 → 12/12,
`ModelBuilderExtension` 15 → 28/28, `Entity`/`Entity<TKey>` 0 → 17/17.

New files: `FileDataProviderTests`, `GenericMemoryDataProviderTests`,
`MemoryReadOnlyDataProviderTests`, `EntityTableBehaviourTests`, `DbProviderBehaviourTests`,
`EntityBaseClassTests`, `ModelBuilderExtensionBehaviourTests`,
`ServiceCollectionServiceExtensionsTests` (111 tests; total 139).

Defects found and fixed (each test failed on the unfixed code — re-run here: 2 failed):

| Defect | Test | Fix |
| --- | --- | --- |
| D1 `FileDataProvider.DeleteAsync` removed the model before locating its folder (the folder is found through the stored model), so it returned `false` and left the folder on disk. | `DeleteAsync_ExistingModel_RemovesModelAndItsFolder` | Delete the files first, then the model; a missing folder no longer blocks removing the model. |
| D2 `FileDataProvider.TryParseKey` never succeeded for `string` keys (`switch` on `default(TKey)`, which is `null`). | `TryParseKey_StringKey_ReturnsTheText` | Dispatch on `typeof(TKey)`; invariant-culture `int` parsing. |

Not reproduced, therefore not claimed: `MemoryReadOnlyDataProvider.ExecuteQueryAsync`
runs the query delegate under the state lock but enumerates its lazy result after the
lock is released. The subagent's probe test passed on the current code, so it was
deleted rather than kept as a skipped test; the method is rewritten in Phase 4 to
materialise inside the lock.

Gate: clean Windows Release build 0/0; 139/139 on net8.0 and net10.0 (0 skipped); Linux
pipeline step 0/0, 139/139 on both.

## Phase 4 — query API

**Status: done** (branch `feature/query-options`). Executes
`../../01-lore/04-overload-options-refactor/`; the eight decisions taken before coding (and their
deviations from that playbook) are recorded in its progress file.

| Item | Result |
| --- | --- |
| SQL predicate | `QueryOptions.Predicate` is `Expression<Func<TEntity,bool>>`, composed before `Skip`/`Count` in `EntityTable.Compose`. Test `AsQueryable_PredicateSkipAndCount_AreTranslatedToSql` checks the generated SQL has `WHERE`/`ORDER BY`/`LIMIT`/`OFFSET`; the Phase 1 count-while-yielding workaround is gone and its regression test still passes. |
| Options object | `bool includeRelatedEntities` replaced by `QueryOptions<TEntity>?` on `AsQueryable`, `GetOneAsync`, `UpdateAsync`, `DeleteAsync`, `DeleteHookAsync`; new `Skip`, `AsNoTracking` (default `false`), `Query`. `grep -rn includeRelatedEntities src` → none. |
| Data-model side | `DataQueryOptions<TDataType>(Predicate, Query)`; `IReadOnlyDataProvider.WhereAsync` and the `Func` overload removed. |
| In-memory `DbProvider` paths | Entity-side `WhereAsync(Func<TEntity,bool>)` (loaded every row) removed — replaced by the SQL `ExecuteQueryAsync(QueryOptions<TEntity>)`. The data-model `ExecuteQueryAsync` **stays in memory**: its delegates are over mapped DTOs the database never sees, and it is the shared `IReadOnlyDataProvider` contract. It now streams unless a `Query` needs the whole sequence; documented on the member and in `docs/04-data-provider-model/`. |
| Lock scope | `MemoryReadOnlyDataProvider.ExecuteQueryAsync` materialises inside the gate; test `ExecuteQueryAsync_LazyQuery_IsMaterialisedBeforeTheFirstItemIsYielded`. |
| Docs | `docs/04-data-provider-model/` written (was a stub); CHANGELOG breaking-change section with migration lines; `docs/README.md`, async conventions doc, `IFileDataProvider` remarks. |
| Gate | Windows Release 0/0; 147/147 on net8.0 and net10.0; Linux pipeline step 0/0, 147/147 on both. Coverage: `Xpleria.BitFlow` 91.7 %, `Xpleria.BitFlow.EFCore` 97.2 %. |

Not done, deliberately (optional in the plan): moving receiver/state notifications outside
the state-provider lock. It changes the ordering guarantee receivers see today (notified
in write order, under the lock) and wants an owner decision, not an autonomous change.
