# 07 — Build and Versioning

Current state of the build configuration (verified 2026-12-04 against the `.props`
files and a clean Release build). History and reasoning live in
`agent-docs/02-forge/03-quality-roadmap/`.

## Files and import chain

| File | Role |
| --- | --- |
| `global.json` | SDK `10.0.100`, `rollForward: latestFeature`. |
| `Directory.Packages.props` | Central Package Management: **every** package version. No `.csproj` carries a `Version=`. |
| `src/Directory.Build.props` → `build/common.prod.props` → `build/common.props` | Library projects. |
| `test/Directory.Build.props` → `build/common.test.props` → `build/common.props` | Test project. |
| `build/common.props` | Shared: C# 12, nullable/implicit usings, analyzers, warnings-as-errors in Release, the source-generator reference. |
| `build/stylecop.json` | StyleCop settings (file header text). |

The `Directory.Build.*` names are case-sensitive on Linux, where the pipeline runs.

## Target frameworks

Owner ruling (2026-12-04): explicit targets are **LTS only**.

| Projects | Targets |
| --- | --- |
| `Xpleria.BitFlow`, `.Abstractions`, `.EFCore`, `.EFCore.Abstractions`, `.EFCore.Sqlite` | `net6.0;net8.0;net10.0` (`build/common.prod.props`) |
| `.EFCore.MySql`, `.EFCore.PostgreSQL`, `.EFCore.SqlServer` | `net8.0;net10.0` (own `.csproj`) |
| `.SourceGenerators` | `netstandard2.0` (Roslyn requirement) |
| `Xpleria.BitFlow.UnitTests` | `net8.0;net10.0` |

Non-LTS consumers resolve the nearest lower LTS asset. Verified with a throwaway
consumer project against the packed `.nupkg`s: `net7.0` → `lib/net6.0`, `net9.0` →
`lib/net8.0`. The `net6.0` assets are compiled and packed, but no test runs on the
.NET 6 runtime (out of support; the test SDK targets net8.0+).

## Package versions

`Directory.Packages.props` groups versions by framework band (conditional `ItemGroup`s
for `net6.0` / `net8.0` / `net10.0`):

- EF Core and the provider packages follow the band's major and take its latest patch.
- `Microsoft.Extensions.*.Abstractions` in the core library stay on each band's `x.0.0`
  floor, so a consumer is never forced onto a newer patch.
- **Security pins** — a direct reference whose only job is to raise a transitive
  version — sit in their own group, each naming the advisory it clears. Today there is
  one: `SQLitePCLRaw.bundle_e_sqlite3` 2.1.14 for the `net6.0` band
  (GHSA-2m69-gcr7-jv3q).

NuGet audit runs on restore and Release treats warnings as errors, so a new advisory
anywhere in the graph fails the build. That is the intended alarm.

## Analyzers and warnings

- Release: `TreatWarningsAsErrors=true` for every project. A Debug build is not evidence.
- Analyzers: `Microsoft.CodeAnalysis.NetAnalyzers` (`AnalysisLevel=latest`),
  `StyleCop.Analyzers` (stable), `Microsoft.VisualStudio.Threading.Analyzers` (not on the
  source generator). `NoWarn`: `SA1210;SA1518;SA1137`.
- Async guardrails, errors in every configuration for library projects (not the test
  project or the source generator): `CA2007;CA1849;VSTHRD003;VSTHRD103;VSTHRD110`
  (`build/common.props`). See `docs/02-async-implementation/0040-best-practices-and-findings.md`.

## Versioning and packing

- One version for all packages: `<Version>` in `build/common.prod.props` (currently
  `0.2.0`). `CHANGELOG.md` keeps an `[Unreleased]` section.
- Release builds pack (`GeneratePackageOnBuild`) with `.snupkg` symbols in each project’s
  `bin/Release` and copy each `.nupkg` to `outputs/packages/` (git-ignored).
- Shared package metadata supplies the public Bitbucket repository and project URLs,
  repository type, tags, copyright and root `README.md`. The SDK’s built-in Bitbucket
  SourceLink provider embeds commit-specific source mappings; untracked sources are embedded.
- Deterministic builds are enabled; `ContinuousIntegrationBuild` is enabled when
  `BITBUCKET_BUILD_NUMBER` is set or `CI=true`. Package validation runs without a baseline.
- The abstractions package includes the generic-arity source generator as an analyzer so
  consumers of its public generation attribute receive it, including via dependencies.
- License: MIT (`PackageLicenseExpression` in `build/common.prod.props`; text in root
  `LICENSE`). Copyright holder Neil Patrao: `Copyright` in `build/common.props`, and the
  source-file header enforced by StyleCop from `build/stylecop.json`.

## CI

`bitbucket-pipelines.yml`, image `mcr.microsoft.com/dotnet/sdk:10.0`: restore, Release
build, tests on every test target (the .NET 8 runtime is installed next to the SDK),
JUnit results under `test-results/`; a parallel ReSharper `inspectcode` step reports
without failing. The gate a change must pass is in `AGENTS.md` ("Build gate").

Local equivalents (Docker required for the Linux part):

- `sh tools/ci-local.sh` runs a pipeline step in the pipeline's image on a clean copy
  of the working tree (no `bin`/`obj`/`.git`). The commands are read from
  `bitbucket-pipelines.yml`, so the two cannot drift. `STEP="Inspect the code"` selects
  the other step. Last line: `CI_LOCAL_EXIT=<code>`.
- `sh tools/gate.sh` = host Release build + every test project on every target +
  `ci-local.sh`. Last line: `GATE_EXIT=<code>`; `SKIP_LINUX=1` skips the Docker part.
- `*.sh` files are checked out with LF (`.gitattributes`), so they run in git-bash and
  in Linux containers alike.

## Read order

Read after `02-async-implementation` (the analyzer rules it documents originate in
this project's build config) and before `08-testing`.
