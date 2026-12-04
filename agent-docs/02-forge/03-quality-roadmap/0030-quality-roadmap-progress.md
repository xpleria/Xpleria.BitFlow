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

Not started.

## Phase 2 — frameworks and dependencies

Not started.

## Phase 3 — coverage

Not started.

## Phase 4 — query API

Not started.
