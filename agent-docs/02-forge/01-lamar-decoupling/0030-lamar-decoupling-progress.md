# Lamar Decoupling — Progress Tracker

**Status as of 2026-10-26: no code changes made yet.** This document is the running
status companion to `0020-lamar-decoupling-plan.md`; it currently records only the verified starting state.
Update the status table in place as each `0020-lamar-decoupling-plan.md` checkbox closes — don't let this
file go stale the way `0010-lamar-decoupling-playbook.md`'s own §5 file list did (see
"Discrepancies found" below).

---

## Status table

One row per file in the real 11-file set (0020-lamar-decoupling-plan.md Phases 1–4), plus the test files
from Phase 6. "Current verified state" reflects the grep/read done on 2026-10-26 —
re-verify, don't trust this table on a later date.

| File | Role (0020-lamar-decoupling-plan.md phase) | Current verified state |
| --- | --- | --- |
| `src/Xpleria.BitFlow/Providers/ReadOnlyDataProvider`4.cs` | Root #1 (Phase 1) | ❌ Not started. `using Lamar;` L13; `IContainer container` ctor param L43; `GetInstance<TStateProvider>()` L47; `GetAllInstances<TReceiver>()` L50; `IContainer Container` property L56. |
| `src/Xpleria.BitFlow/AddQueueProcessor`4.cs` | Root #3 — captive-dependency fix (Phase 2) | ❌ Not started. `using Lamar;` L14; `IContainer container` ctor param L46; resolves L50–51; `Container` property L75; **second** resolve in `QueueProcessor()` L143 (the long-lived-instance bug Phase 2 fixes). |
| `src/Xpleria.BitFlow/StateProviders/ReadOnlyStateProvider`1.cs` | Root #2 — param removal (Phase 3) | ❌ Not started. `using Lamar;` L9; `IContainer container` primary-ctor param L24; unused `Container` property L30. |
| `src/Xpleria.BitFlow/StateProviders/StateProvider`1.cs` | Root #2 companion — param removal (Phase 3) | ❌ Not started. `using Lamar;` L11; `IContainer container` primary-ctor param L23, forwarded to base L24. |
| `src/Xpleria.BitFlow/Providers/DataProvider`4.cs` | Pass-through (Phase 4) | ❌ Not started. `using Lamar;` L11; `IContainer container` ctor param L32, forwarded, no direct use. |
| `src/Xpleria.BitFlow/Providers/FileDataProvider`5.cs` | Pass-through (Phase 4) | ❌ Not started. `using Lamar;` L15; `IContainer container` ctor param L55, forwarded, no direct use. |
| `src/Xpleria.BitFlow/Providers/GenericMemoryDataProvider`5.cs` | Pass-through (Phase 4) | ❌ Not started. `using Lamar;` L12; `IContainer container` ctor param L36, forwarded, no direct use. |
| `src/Xpleria.BitFlow/Providers/MemoryDataProvider`5.cs` | Pass-through (Phase 4) | ❌ Not started. `using Lamar;` L10; `IContainer container` ctor param L34, forwarded, no direct use. |
| `src/Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider`5.cs` | Pass-through + direct call (Phase 4) | ❌ Not started. `using Lamar;` L14; `IContainer container` ctor param L44; direct `this.Container.GetInstance<TDataStore>()` at L45. |
| `src/Xpleria.BitFlow.EFCore/EntityTable`3.cs` | Pass-through + direct call (Phase 4) | ❌ Not started. `using Lamar;` L15; `IContainer container` primary-ctor param L24; `Container` property L34; direct `this.Container.GetInstance<TDbContext>()` in `GetDbContext()` L197. |
| `src/Xpleria.BitFlow.EFCore/Providers/DbProvider`6.cs` | Pass-through + direct call (Phase 4) | ❌ Not started. `using Lamar;` L15; `IContainer container` ctor param L35, forwarded (no own `Container` property); direct `this.Container.GetInstance<TTable>()` in `EntityTable` property L45. |
| `src/Xpleria.BitFlow/Xpleria.BitFLow.csproj` | Package reference (Phase 0) | ❌ Not started. `<PackageReference Include="Lamar" Version="$(LamarPkgVer)" />` present (L9). |
| `build/common.props` | `LamarPkgVer` definition (Phase 0) | ❌ Not started. `<LamarPkgVer>13.0.0</LamarPkgVer>` present at L42, **in this repo**, not an external parent repo (see Discrepancies). |
| `test/Xpleria.BitFlow.UnitTests/TestSupport.cs` | Test fallout (Phase 6) | ❌ Not started. `using Lamar;` L15; `IContainer container` ctor params at L69 (`TestReadOnlyStateProvider`), L112 (`TestStateProvider`), L171 (`TestMemoryDataProvider`). |
| `test/Xpleria.BitFlow.UnitTests/ProviderAndStateTests.cs` | Test fallout (Phase 6) | ❌ Not started. `using Lamar;` L12; Lamar `ServiceRegistry`-style registration calling `_.GetInstance<IContainer>()` at L90. |

Generated lower-arity files (`DataProvider`2/3.cs`, `ReadOnlyDataProvider`2/3.cs`,
`MemoryDataProvider`2/3/4.cs`, `MemoryReadOnlyDataProvider`2/3/4.cs`,
`GenericMemoryDataProvider`2/3/4.cs`, `FileDataProvider`2/3/4.cs`,
`DbProvider`4/5.cs`) are **not listed** — they do not exist as hand-written source;
see 0020-lamar-decoupling-plan.md Phase 5 for the generator-output check that replaces editing them.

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
