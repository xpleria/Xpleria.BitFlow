# Lamar Decoupling — Staged Implementation Plan

> Verified against source on 2026-10-26 by re-running
> `grep -rln "Lamar\|IContainer" --include=*.cs src/ | grep -v /obj/` and reading every
> hit (and the surrounding class) directly — not copied from
> `0010-lamar-decoupling-playbook.md`'s own prose. See `0030-lamar-decoupling-progress.md`'s "known risks" and
> "discrepancies" sections for where this plan corrects the playbook.
>
> The playbook's banner claim of **11 production files under `src/`** is confirmed
> correct. Its §5 "mechanical pass-through" file list (~24 files, including
> `DataProvider`2.cs`/`3.cs`, `ReadOnlyDataProvider`2.cs`/`3.cs`,
> `MemoryDataProvider`2/3/4.cs`, `MemoryReadOnlyDataProvider`2/3/4.cs`,
> `GenericMemoryDataProvider`2/3/4.cs`, `FileDataProvider`2/3/4.cs`,
> `DbProvider`4/5.cs`) is **stale/wrong** — those lower-arity files do not exist as
> hand-written source. `src/Xpleria.BitFlow.SourceGenerators/` (a Roslyn source
> generator driven by `GenerateGenericArityAttribute`/`GenericArityGenerator.cs`)
> generates the lower-arity wrapper classes from the single highest-arity
> hand-written file per family (e.g. `DataProvider`4.cs` is the only hand-written
> `DataProvider`, and the generator emits `DataProvider`2`/`3` wrappers at build
> time). **This plan only lists the 11 real files**; see Phase 4 for why no
> additional mechanical edits are needed beyond them, and Phase 5 for a check that
> the generator output itself needs no change.

---

## Phase 0 — Package changes

- [ ] **`src/Xpleria.BitFlow/Xpleria.BitFLow.csproj`** — remove the `Lamar`
      `PackageReference` (currently `<PackageReference Include="Lamar"
      Version="$(LamarPkgVer)" />` at line 9) and add
      `Microsoft.Extensions.DependencyInjection.Abstractions`.
      **Correction to playbook §1:** the existing Microsoft-package version property
      in this file is `$(MicrosoftFrameworkPkgVer)` (line 10, used for
      `Microsoft.Extensions.Logging.Abstractions`), **not** `$(MicrosoftPkgVer)` as
      the playbook states — reuse the real property name.
- [ ] **`build/common.props`** — remove the `<LamarPkgVer>13.0.0</LamarPkgVer>`
      property (line 42) once no `.csproj` references it.
      **Correction to playbook §1:** the playbook says this property lives "outside
      this archive" in a parent repo's `Directory.build.props` →
      `build/common.prod.props`. That's wrong for this checkout: `LamarPkgVer` is
      defined directly in **this repo's** `build/common.props` (confirmed by
      `grep -rln "LamarPkgVer" .`, which also hits `build/common.props`,
      `src/Xpleria.BitFlow/Xpleria.BitFLow.csproj`, and the playbook doc itself —
      no parent-repo file is involved). Remove it from `build/common.props` in this
      checkout, not from some external file.
- [ ] Remove every `using Lamar;` statement repo-wide once the package reference is
      gone and the compiler flags them (do not hand-hunt). Confirmed current
      `using Lamar;` lines (production, `src/`): `ReadOnlyDataProvider`4.cs:11`,
      `AddQueueProcessor`4.cs:14`, `ReadOnlyStateProvider`1.cs:9`,
      `StateProvider`1.cs:11`, `DataProvider`4.cs:11`, `FileDataProvider`5.cs:15`,
      `GenericMemoryDataProvider`5.cs:12`, `MemoryDataProvider`5.cs:10`,
      `MemoryReadOnlyDataProvider`5.cs:14`, `EntityTable`3.cs:15`,
      `DbProvider`6.cs:15`.
- [ ] Leave `test/Xpleria.BitFlow.UnitTests` and any host/application project alone
      in this phase — see Phase 6 for what the test project needs once production
      code changes, and do not touch Lamar in a host app per playbook §1.

---

## Phase 1 — Root point #1: `src/Xpleria.BitFlow/Providers/ReadOnlyDataProvider`4.cs`

Base of the whole provider hierarchy; the only class that resolves `TStateProvider`
and `TReceiver` itself.

- [ ] Verified current usage (re-confirm these line numbers before editing, in case
      the file has drifted since this doc was written):
      - Line 13: `using Lamar;`
      - Line 43: ctor parameter `IContainer container`
      - Line 47: `this.StateProvider = this.Container.GetInstance<TStateProvider>();`
      - Line 50: `this.Receivers = this.Container.GetAllInstances<TReceiver>();`
      - Line 56: `protected IContainer Container { get; }`
  Change the ctor parameter to `IServiceProvider serviceProvider`, the property to
  `protected IServiceProvider ServiceProvider { get; }`, swap
  `GetInstance<TStateProvider>()` → `GetRequiredService<TStateProvider>()`, and
  `GetAllInstances<TReceiver>()` → `GetServices<TReceiver>().ToList()` (needs
  `using System.Linq;` and `using Microsoft.Extensions.DependencyInjection;`). Per
  playbook §2, this is the one file where the parameter is genuinely used for two
  distinct resolutions — keep both, just retype them.

---

## Phase 2 — Root point #3: `src/Xpleria.BitFlow/AddQueueProcessor`4.cs` (captive-dependency fix)

Not part of the provider hierarchy. Runs a long-running background thread; the one
file with a real lifetime-safety bug to fix, not just a type swap.

- [ ] Verified current usage:
      - Line 14: `using Lamar;`
      - Line 46: ctor parameter `IContainer container`
      - Lines 50–51: ctor resolves `this.Provider = this.Container.GetInstance<TProvider>();`
        and `this.StateProvider = this.Container.GetInstance<TStateProvider>();`
      - Line 75: `protected IContainer Container { get; }`
      - Line 143: `QueueProcessor()` re-resolves
        `this.Provider = this.Container.GetInstance<TProvider>();` a second time
  Replace the `IContainer` ctor parameter with `IServiceScopeFactory scopeFactory`.
  Resolve `TStateProvider` once from a scope created at construction time (document
  the singleton-shaped assumption per playbook §3). In `QueueProcessor()`'s flush
  loop, create a fresh `using var scope = this.ScopeFactory.CreateScope();` **every
  flush** and resolve `TProvider` from `scope.ServiceProvider` inside that `using`,
  rather than holding one instance for the process lifetime — this is the actual
  captive-dependency fix, not a renaming exercise. Fix the `dataList.Clear()` bug
  (playbook §3 — the dequeued list is never cleared, so previously-flushed items get
  re-added on every subsequent flush) in the same change, since the method body is
  already being rewritten. Remove the `Provider` property if nothing outside
  `QueueProcessor()` reads it (check `Flush()`/`EnqueueAdd()` first).

---

## Phase 3 — Root point #2: `ReadOnlyStateProvider`1.cs` / `StateProvider`1.cs` (parameter removal)

The `container` here is stored and never dereferenced — delete it, don't retype it.

- [ ] **`src/Xpleria.BitFlow/StateProviders/ReadOnlyStateProvider`1.cs`** — verified:
      - Line 9: `using Lamar;`
      - Line 24: primary-ctor parameter `IContainer container`
      - Line 30: `protected IContainer Container { get; } = container;`
      Confirmed by grep that no `GetInstance`/`GetAllInstances` call exists anywhere
      in this file — remove the `container` parameter and the `Container` property
      entirely rather than retyping them. This is a breaking constructor-signature
      change: update every call site (Phase 4, plus any `new ReadOnlyStateProvider`/
      `new StateProvider<` call sites — grep for those specifically; none were found
      in `src/` as of this check, but re-grep before declaring done since DI
      registration usually constructs these reflectively and may not show up as a
      literal `new` call site).
- [ ] **`src/Xpleria.BitFlow/StateProviders/StateProvider`1.cs`** — verified:
      - Line 11: `using Lamar;`
      - Line 23: primary-ctor parameter `IContainer container`
      - Line 24: forwards `container` straight to the `ReadOnlyStateProvider<TDataType>`
        base constructor; this class declares no `Container` property of its own.
      Drop the `container` parameter here too and stop forwarding it, once Phase 3's
      base-class change lands.

---

## Phase 4 — Remaining pass-through / direct-call files (the real file set, not playbook §5's stale list)

These are the 6 remaining files from the 11-file grep hit list, each confirmed by
direct inspection. All are hand-written, highest-arity files for their family — the
source generator (Phase 5) derives the lower-arity variants from these at build time,
so editing these 6 is sufficient; no lower-arity `.cs` files exist to edit by hand.

- [ ] **`src/Xpleria.BitFlow/Providers/DataProvider`4.cs`** — pure pass-through.
      Line 11: `using Lamar;`. Line 32: primary-ctor parameter `IContainer container`
      forwarded to `ReadOnlyDataProvider<...>` base, no direct `Container` use in
      this file. Swap `IContainer container` → `IServiceProvider serviceProvider`.
- [ ] **`src/Xpleria.BitFlow/Providers/FileDataProvider`5.cs`** — pure pass-through.
      Line 15: `using Lamar;`. Line 55: ctor parameter `IContainer container`
      forwarded to base, no direct use. Same swap.
- [ ] **`src/Xpleria.BitFlow/Providers/GenericMemoryDataProvider`5.cs`** — pure
      pass-through. Line 12: `using Lamar;`. Line 36: primary-ctor parameter
      `IContainer container` forwarded to base, no direct use. Same swap.
- [ ] **`src/Xpleria.BitFlow/Providers/MemoryDataProvider`5.cs`** — pure
      pass-through. Line 10: `using Lamar;`. Line 34: primary-ctor parameter
      `IContainer container` forwarded to base, no direct use. Same swap.
- [ ] **`src/Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider`5.cs`** —
      pass-through **plus one direct resolution**. Line 14: `using Lamar;`.
      Line 44: ctor parameter `IContainer container`. Line 45:
      `: base(container, logger) => this.DataStore = this.Container.GetInstance<TDataStore>();`
      — swap the parameter, and change the direct call to
      `this.ServiceProvider.GetRequiredService<TDataStore>()`.
- [ ] **`src/Xpleria.BitFlow.EFCore/EntityTable`3.cs`** — pass-through plus one
      direct resolution, in the EFCore project. Line 15: `using Lamar;`. Line 24:
      primary-ctor parameter `IContainer container`. Line 34:
      `protected IContainer Container { get; } = container;`. Line 197:
      `protected virtual TDbContext GetDbContext() => this.Container.GetInstance<TDbContext>();`
      — swap parameter/property to `IServiceProvider`/`ServiceProvider`, and change
      line 197 to `this.ServiceProvider.GetRequiredService<TDbContext>();`.
- [ ] **`src/Xpleria.BitFlow.EFCore/Providers/DbProvider`6.cs`** — pass-through plus
      one direct resolution. Line 15: `using Lamar;`. Line 35: primary-ctor
      parameter `IContainer container`, forwarded to `DataProvider<...>` base — no
      `Container` property declared in this file itself. Line 45:
      `protected TTable EntityTable => this.Container.GetInstance<TTable>();`
      (inherited `Container` property, renamed in Phase 1) — becomes
      `this.ServiceProvider.GetRequiredService<TTable>();`. Per playbook §2, verify
      this still resolves a **fresh** `TTable` per property access (it's a property,
      not a field, specifically for that reason) and flag — don't silently
      "fix" — if any derived provider in this hierarchy is ever registered
      `Singleton` while `TTable`/`TDbContext` is `Scoped`.

Rename every surviving `Container`/`container` identifier to `ServiceProvider`/
`serviceProvider` consistently across all 8 files touched in Phases 1 and 4 — don't
leave a mix of old and new names.

---

## Phase 5 — Source generator sanity check (new phase vs. playbook; not in §5)

The playbook's §5 list implies ~24 hand-written mechanical files exist; verification
in this plan's header shows only the 6 files in Phase 4 are hand-written — the rest
are generated. This phase exists because that generator output was never inspected
by the playbook and must be checked once, even though no manual edit is expected.

- [ ] Read `src/Xpleria.BitFlow.SourceGenerators/GenericArityGenerator.cs` and
      `WrapperGenerator.cs` to confirm the generated lower-arity wrapper classes
      (`DataProvider`2`/`3`, `ReadOnlyDataProvider`2`/`3`,
      `MemoryDataProvider`2/3/4`, `MemoryReadOnlyDataProvider`2/3/4`,
      `GenericMemoryDataProvider`2/3/4`, `FileDataProvider`2/3/4`,
      `DbProvider`4/5`) are emitted purely by forwarding to the Phase-1/Phase-4
      base/hand-written classes and contain no generator-emitted `Lamar`/
      `IContainer` text of their own (e.g. no hardcoded `IContainer` in a template
      string inside the generator). If the generator does emit `IContainer` as a
      literal in a template, that template needs the same type swap as Phase 4 —
      update it, don't just update the hand-written files and assume generated
      output inherits the fix for free.
- [ ] After Phases 1–4 land, do a clean rebuild and inspect the generator's emitted
      source (e.g. via `dotnet build` with `EmitCompilerGeneratedFiles` or the
      generator's own debug dump, if configured) for any remaining `IContainer`
      text, rather than assuming Phase 5's first checkbox was exhaustive.

---

## Phase 6 — Test project and call-site fallout

Out of scope for "production files" (the task's 11-file list is `src/`-only), but
required for the solution to build green once Phases 1–4 land.

- [ ] **`test/Xpleria.BitFlow.UnitTests/TestSupport.cs`** — verified Lamar/IContainer
      usage at lines 15 (`using Lamar;`), 69 (`TestReadOnlyStateProvider` ctor takes
      `IContainer container`), 112 (`TestStateProvider` ctor takes `IContainer
      container`), 171 (`TestMemoryDataProvider` ctor takes `IContainer container`).
      Update each to match its production base class's new signature (drop the
      parameter for the `StateProvider` family per Phase 3; retype to
      `IServiceProvider` for the `MemoryDataProvider` family per Phase 4).
- [ ] **`test/Xpleria.BitFlow.UnitTests/ProviderAndStateTests.cs`** — verified usage
      at lines 12 (`using Lamar;`) and 90 (Lamar `ServiceRegistry`-style
      `cfg.For<TestReadOnlyStateProvider>().Use(_ => new
      TestReadOnlyStateProvider(_.GetInstance<IContainer>(), ...))` registration).
      This file constructs a real Lamar container as the test's DI container — it
      can keep using Lamar as the *container implementation* under test (per
      playbook §1, consuming apps/tests may still choose Lamar), but the
      `_.GetInstance<IContainer>()` call and the constructor call must drop in
      line with Phase 3's parameter removal, and more generally this test is the
      best candidate to extend into the two regression tests from Phase 7.
- [ ] Grep the whole repo (not just `src/`) for `new ReadOnlyStateProvider` /
      `new StateProvider<` / `new AddQueueProcessor` / direct `IContainer` casts
      one more time after Phases 1–4 land, in case a reflective/DI-registration
      call site was missed by the compiler.

---

## Phase 7 — Verification

- [ ] `grep -rn "Lamar\|IContainer" --include=*.cs src/ | grep -v /obj/` → zero
      production hits (test project may still legitimately reference Lamar as a
      container implementation under test, per Phase 6).
- [ ] `grep -rln "LamarPkgVer" .` → zero hits (see Phase 0's correction: check
      `build/common.props`, not an external parent-repo file).
- [ ] Build the full solution: `dotnet build Xpleria.BitFlow.slnx` (this repo uses
      the newer `.slnx` solution format at the repo root — there is no `.sln` file;
      don't look for one). Any compile error should fall into one of two buckets per
      playbook §6: a missed file from Phase 4, or a missed `StateProvider`/
      `ReadOnlyStateProvider` call site from Phase 3 — flag anything outside those
      two buckets as a sign this plan's file inventory is incomplete.
- [ ] Confirm `src/Xpleria.BitFlow/Xpleria.BitFLow.csproj` references
      `Microsoft.Extensions.DependencyInjection.Abstractions` specifically, not the
      full `Microsoft.Extensions.DependencyInjection` package.
- [ ] Run `test/Xpleria.BitFlow.UnitTests` and confirm it passes.
- [ ] Add the `GetServices<TReceiver>()`-registers-twice regression test described
      in playbook §6.5.
- [ ] Add the `AddQueueProcessor` captive-dependency regression test described in
      playbook §6.6 (register `TProvider` as `Scoped`, confirm the background loop
      survives two flush cycles without throwing or reusing one instance).
