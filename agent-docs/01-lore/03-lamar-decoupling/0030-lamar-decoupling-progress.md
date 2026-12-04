# Lamar Decoupling — Progress Tracker

**Status as of 2026-10-27: DONE.** All 13 files below were migrated on branch
`feature/lamar-decoupling` (commit `e704c31`), pushed, build-verified clean across all 5
src target frameworks (net6.0/7.0/8.0/9.0/10.0) and both test TFMs (net8.0/net10.0), and
`dotnet test` passes 21/21 on both test TFMs. Not yet merged to `master` — awaiting
review/PR. This document is the running status companion to `0020-lamar-decoupling-plan.md`.

---

## Status table

One row per file in the real 11-file set (0020-lamar-decoupling-plan.md Phases 1–4), plus the test files
from Phase 6. "Current verified state" reflects the `dotnet build`/`dotnet test` run on 2026-10-27.

| File | Role (0020-lamar-decoupling-plan.md phase) | Current verified state |
| --- | --- | --- |
| `src/Xpleria.BitFlow/Providers/ReadOnlyDataProvider`4.cs` | Root #1 (Phase 1) | ✅ Done. `IServiceProvider serviceProvider` ctor param; `GetRequiredService<TStateProvider>()`; `GetServices<TReceiver>().ToList()`; `IServiceProvider ServiceProvider` property. |
| `src/Xpleria.BitFlow/AddQueueProcessor`4.cs` | Root #3 — captive-dependency fix (Phase 2) | ✅ Done. Ctor now takes `IServiceScopeFactory scopeFactory` (not `IServiceProvider`); `TStateProvider` resolved once at construction from an init-only scope (long-lived collaborator); `TProvider` resolved **fresh per batch** from a `scopeFactory.CreateAsyncScope()` in `QueueProcessorAsync()`, disposed in a `try`/`finally` after `WriteBatchAsync`. The `dataList.Clear()` call the playbook flagged was already present in the live source pre-migration — not a bug that needed fixing here. |
| `src/Xpleria.BitFlow/StateProviders/ReadOnlyStateProvider`1.cs` | Root #2 — param removal (Phase 3) | ✅ Done. `IContainer container` primary-ctor param and the unused `Container` property removed entirely (confirmed nothing in the class or its derived types read it). |
| `src/Xpleria.BitFlow/StateProviders/StateProvider`1.cs` | Root #2 companion — param removal (Phase 3) | ✅ Done. `IContainer container` primary-ctor param removed; base call updated to match. |
| `src/Xpleria.BitFlow/Providers/DataProvider`4.cs` | Pass-through (Phase 4) | ✅ Done. `IServiceProvider serviceProvider` ctor param, forwarded to base. |
| `src/Xpleria.BitFlow/Providers/FileDataProvider`5.cs` | Pass-through (Phase 4) | ✅ Done. `IServiceProvider serviceProvider` ctor param, forwarded to base; stale "IoC container" prose comment also corrected. |
| `src/Xpleria.BitFlow/Providers/GenericMemoryDataProvider`5.cs` | Pass-through (Phase 4) | ✅ Done. `IServiceProvider serviceProvider` ctor param, forwarded to base. |
| `src/Xpleria.BitFlow/Providers/MemoryDataProvider`5.cs` | Pass-through (Phase 4) | ✅ Done. `IServiceProvider serviceProvider` ctor param, forwarded to base. |
| `src/Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider`5.cs` | Pass-through + direct call (Phase 4) | ✅ Done. `IServiceProvider serviceProvider` ctor param; `this.ServiceProvider.GetRequiredService<TDataStore>()`. |
| `src/Xpleria.BitFlow.EFCore/EntityTable`3.cs` | Pass-through + direct call (Phase 4) | ✅ Done. `IServiceProvider serviceProvider` primary-ctor param; `ServiceProvider` property; `this.ServiceProvider.GetRequiredService<TDbContext>()` in `GetDbContext()`. |
| `src/Xpleria.BitFlow.EFCore/Providers/DbProvider`6.cs` | Pass-through + direct call (Phase 4) | ✅ Done. `IServiceProvider serviceProvider` ctor param, forwarded (no own `ServiceProvider` property — inherits the base's); `this.ServiceProvider.GetRequiredService<TTable>()` in `EntityTable` property getter — still resolved fresh on every access, preserving the lifetime-scoping property this file relied on (see "Known risks" below, still applicable). |
| `src/Xpleria.BitFlow/Xpleria.BitFLow.csproj` | Package reference (Phase 0) | ✅ Done. `Lamar` replaced with `Microsoft.Extensions.DependencyInjection.Abstractions` (same `$(MicrosoftFrameworkPkgVer)` as the existing Logging.Abstractions reference). |
| `build/common.props` | `LamarPkgVer` definition (Phase 0) | ✅ Done. `<LamarPkgVer>` line removed. |
| `test/Xpleria.BitFlow.UnitTests/TestSupport.cs` | Test fallout (Phase 6) | ✅ Done. All `IContainer container` ctor params removed/replaced with `IServiceProvider serviceProvider`; `this.Container.GetAllInstances<TestReceiver>()` → `this.ServiceProvider.GetServices<TestReceiver>()`. |
| `test/Xpleria.BitFlow.UnitTests/ProviderAndStateTests.cs`, `AsyncMigrationRegressionTests.cs`, `SqliteEntityTableTests.cs` | Test fallout (Phase 6) | ✅ Done, and taken further than the playbook anticipated: every `new Container(cfg => ...)` Lamar `ServiceRegistry` fluent-registration block replaced with `new ServiceCollection()` + `.AddTransient/.AddSingleton(...)` + `.BuildServiceProvider()`. Lamar is no longer referenced anywhere in `test/`, not kept as "a container under test" (see "Known risks" below — that risk did not materialize; it was simpler to drop Lamar from tests too than keep a second DI story alive just for tests). `AddQueueProcessor` call sites updated to pass `serviceProvider.GetRequiredService<IServiceScopeFactory>()` instead of the provider/container directly. |

Generated lower-arity files (`DataProvider`2/3.cs`, `ReadOnlyDataProvider`2/3.cs`,
`MemoryDataProvider`2/3/4.cs`, `MemoryReadOnlyDataProvider`2/3/4.cs`,
`GenericMemoryDataProvider`2/3/4.cs`, `FileDataProvider`2/3/4.cs`,
`DbProvider`4/5.cs`) are **not listed** — they do not exist as hand-written source;
the source generator (`src/Xpleria.BitFlow.SourceGenerators/`) derives them from the one
hand-written highest-arity file per family at build time, so they pick up the new
`IServiceProvider`-based constructor signature automatically. Confirmed by the clean
build across all 5 target frameworks above (Phase 5's generator-output check).

---

## Verification commands

Run these from the repo root (`D:/Desk/Workspace/CS/Libs/Xpleria.BitFlow`, forward
slashes, bash/MSYS).

```bash
# 1. Core "is it done" check — should be 0 hits in src/ once 0020-lamar-decoupling-plan.md's Phases 0-5 land
#    (test/ may still legitimately reference Lamar as a container-under-test; see Phase 6)
grep -rln "Lamar\|IContainer" --include=*.cs src/ | grep -v /obj/

# 2. Same check across the whole repo, including test/ and the playbook doc itself
#    (the playbook doc and this Plan/Progress pair will always show up — that's expected,
#    they're prose describing Lamar, not code using it)
grep -rn "Lamar\|IContainer" --include=*.cs .

# 3. MSBuild property cleanup check — should be 0 hits once build/common.props is edited
grep -rln "LamarPkgVer" . | grep -v /obj/ | grep -v /bin/ | grep -v /.vs/

# 4. csproj package-reference check
grep -rln "Lamar" --include=*.csproj .

# 5. Full solution build (repo root uses the newer .slnx format, no .sln file exists)
dotnet build Xpleria.BitFlow.slnx

# 6. Confirm the right DI package is referenced, not the full concrete-container package
grep -n "Microsoft.Extensions.DependencyInjection" src/Xpleria.BitFlow/Xpleria.BitFLow.csproj

# 7. Run the unit test project once it compiles
dotnet test test/Xpleria.BitFlow.UnitTests/Xpleria.BitFlow.UnitTests.csproj
```

---

## Known risks / things a reviewer must not take on trust

Pulled from playbook §2–§3 — restated here so a reviewer checking off `0020-lamar-decoupling-plan.md`
boxes sees the hazards without re-reading the whole playbook.

- **`AddQueueProcessor`4.cs` captive-dependency risk (playbook §3).** The original
  code resolves `TProvider` **once**, in the constructor, from whatever
  `IContainer` it was handed, then runs `QueueProcessor()` on a dedicated
  `TaskCreationOptions.LongRunning` background thread for the rest of the process's
  life, reusing that one resolved instance (it re-resolves a second time at the top
  of `QueueProcessor()`, suggesting the original author already suspected staleness
  but didn't fix it). If `TProvider` — or anything it depends on, e.g. a
  `DbContext` — is registered `Scoped`, naively swapping `IContainer` for
  `IServiceProvider` and keeping the "resolve once, hold forever" pattern
  reproduces the exact same captive-dependency bug under a new type name: using a
  scoped service long after its scope should have ended, which throws with ASP.NET
  Core scope-validation enabled and silently corrupts shared state without it. **A
  reviewer must not accept "I swapped `IContainer` for `IServiceProvider` in
  `AddQueueProcessor`4.cs`" as done** — verify the fix actually creates a fresh
  `IServiceScopeFactory`-backed scope **per flush**, disposes it immediately after,
  and that the `dataList.Clear()` bug (previously-flushed items re-added on every
  subsequent flush, because the list was never cleared) was fixed in the same
  change. Confirm with the Phase 7 regression test (register `TProvider` as
  `Scoped`, run two flush cycles, assert no exception and no instance reuse) —
  don't accept a code read as sufficient evidence.
- **`DbProvider`6.cs` lifetime-scoping caveat (playbook §2, last paragraph).**
  `EntityTable` is a **property**, not a constructor-assigned field, specifically so
  it resolves a fresh `TTable` on every access. After the Phase 4 edit
  (`this.Container.GetInstance<TTable>()` → `this.ServiceProvider.GetRequiredService<TTable>()`),
  this still only resolves fresh *if* the captured `IServiceProvider` is itself
  scoped appropriately relative to `TTable`'s registration lifetime. **A reviewer
  must verify, not assume,** the DI registration lifetime of `TTable`/`TDbContext`
  and of `DbProvider`/`ReadOnlyDataProvider` itself in the consuming application —
  this repo's own `ServiceCollectionServiceExtensions.cs` registers the provider
  types but the *consuming app* chooses lifetimes. If any derived provider in this
  hierarchy is ever registered `Singleton` while `TTable`/`TDbContext` is `Scoped`,
  that is the same captive-dependency pattern as `AddQueueProcessor`4.cs`, just
  surfaced through a property getter instead of a background thread — flag it,
  don't silently "fix" it by picking a lifetime unilaterally.
- **Test project uses Lamar as the container-under-test, not just as a type to
  delete (Phase 6).** `ProviderAndStateTests.cs` builds a real Lamar
  `ServiceRegistry`/container to drive its tests. Per playbook §1, a consuming
  app/test is allowed to keep using Lamar's actual container implementation — the
  point of this migration is that the **library** no longer *requires* Lamar
  specifically, not that nothing in the solution may reference it. Don't flag
  continued Lamar usage in `test/` as a regression on its own; flag it only if the
  test still relies on `IContainer`-specific APIs (`GetInstance`/`GetAllInstances`)
  at a call site that should now be going through `IServiceProvider`/
  `IServiceScopeFactory`.

---

## Discrepancies found vs. `0010-lamar-decoupling-playbook.md` (do not edit that file — recorded here instead)

- **Banner's 11-file claim: confirmed correct.** The exact 11 files listed in the
  playbook's top banner and in `agent-docs/README.md`'s status table match this
  re-verification exactly, with no additions or removals.
- **§5's ~24-file "mechanical pass-through" list is substantially wrong.** 18 of
  the ~24 named files (`DataProvider`2/3.cs`, `ReadOnlyDataProvider`2/3.cs`,
  `MemoryDataProvider`2/3/4.cs`, `MemoryReadOnlyDataProvider`2/3/4.cs`,
  `GenericMemoryDataProvider`2/3/4.cs`, `FileDataProvider`2/3/4.cs`,
  `DbProvider`4/5.cs`) **do not exist** anywhere in `src/` as hand-written files.
  This repo has a Roslyn source generator project
  (`src/Xpleria.BitFlow.SourceGenerators/`, driven by
  `GenerateGenericArityAttribute`/`GenericArityGenerator.cs`/`WrapperGenerator.cs`)
  that generates the lower-arity variants of each provider family from a single
  hand-written highest-arity file. Only that one hand-written file per family
  exists in source (e.g. `DataProvider`4.cs`, not `DataProvider`2/3.cs`). 0020-lamar-decoupling-plan.md's
  Phase 4 lists the real 6 remaining files; Phase 5 adds a generator-output check
  that the original playbook never considered.
- **§1's `$(MicrosoftPkgVer)` property name is wrong.** The actual property used
  for `Microsoft.Extensions.Logging.Abstractions` in
  `src/Xpleria.BitFlow/Xpleria.BitFLow.csproj` is `$(MicrosoftFrameworkPkgVer)`
  (confirmed in `build/common.props`, lines 49/53/57/61/65 for each target
  framework). There is no `$(MicrosoftPkgVer)` property anywhere in the repo.
- **§1's claim that `$(LamarPkgVer)` is defined "outside this archive" in a parent
  repo's `Directory.build.props` → `build/common.prod.props` is wrong for this
  checkout.** `LamarPkgVer` is defined directly in **this repo's**
  `build/common.props` (line 42). `build/common.prod.props` exists in this repo too
  but only `Import`s `common.props` — it does not itself define the property. No
  file outside this checkout needs to be located or edited.
- **"24 pass-through files" count in the Definition-of-done checklist (playbook
  bottom, item "All 24 pass-through files in §5 are updated...") inherits the same
  §5 error** — the real count of files needing a mechanical edit (beyond the three
  root points) is 6, not 24-minus-root-points.

---

## Progress update — 2026-12-04

- **Merged.** The "not yet merged to `master`" line above is superseded: PR #4 merged
  `feature/lamar-decoupling` into `master` as `e8209af` (2026-10-28). The remote branch has
  since been deleted.
- **Re-verified on `master`:** `grep -rln "Lamar\|IContainer" --include=*.cs src/ test/` →
  0 hits; `Lamar` appears in no `.csproj`/`.props`.
- **Moved** from `agent-docs/02-forge/01-lamar-decoupling/` to
  `agent-docs/01-lore/03-lamar-decoupling/` (quality roadmap Phase 0). The body above is
  unchanged so existing citations stay valid; file names it cites
  (`Xpleria.BitFLow.csproj`, `Directory.build.props`) were renamed in the same phase to
  `Xpleria.BitFlow.csproj` / `Directory.Build.props`.
