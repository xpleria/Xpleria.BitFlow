> **Status: not done** (verified 2026-10-26 against source, not just this doc's own
> claims). `grep -rln "Lamar\|IContainer" --include=*.cs src/ | grep -v /obj/` still
> hits 11 production files: `Providers/ReadOnlyDataProvider`4.cs`,
> `Providers/DataProvider`4.cs`, `Providers/FileDataProvider`5.cs`,
> `Providers/GenericMemoryDataProvider`5.cs`, `Providers/MemoryDataProvider`5.cs`,
> `Providers/MemoryReadOnlyDataProvider`5.cs`, `StateProviders/ReadOnlyStateProvider`1.cs`,
> `StateProviders/StateProvider`1.cs`, `AddQueueProcessor`4.cs` (all in `Xpleria.BitFlow`),
> plus `Xpleria.BitFlow.EFCore/EntityTable`3.cs` and
> `Xpleria.BitFlow.EFCore/Providers/DbProvider`6.cs`. This playbook is the live plan for
> that work, not historical record — update it in place as files are converted, rather
> than leaving this status note as the only record of progress.

# BitFlow: Decoupling from Lamar Playbook

**Audience:** AI coding agents (Claude Code or similar) working autonomously or semi-autonomously on the `Xpleria.BitFlow` solution.
**Goal:** Remove the hard dependency on `Lamar.IContainer` from every library project and depend only on the standard `Microsoft.Extensions.DependencyInjection.Abstractions` types (`IServiceProvider`, `IServiceScopeFactory`), so the library works in any DI container that implements the standard abstractions (the built-in ASP.NET Core container, Autofac, Lamar itself, etc.) rather than requiring Lamar specifically.

Read this whole document before making changes — §2 identifies one place where a naive find-and-replace would introduce a real bug (captive-dependency / disposed-scope risk), and §3 identifies a place where the right fix is to delete a parameter, not retype it.

---

## 0. What's actually going on today (read this first)

Good news: this is a smaller migration than it might look. A repo-wide search shows:

- **No interface** (`I*.cs` file) references `Lamar` or `IContainer`. The dependency is entirely inside concrete classes — this means the public *contracts* don't change, only constructors and a handful of internal resolutions. No consumer-facing interface signature changes are needed for this migration.
- **DI *registration*** (`ServiceCollectionServiceExtensions.cs`) already goes through the standard `Microsoft.Extensions.DependencyInjection.IServiceCollection` — `services.AddScoped(...)`, `s.GetService<T>()`. That file needs **no changes**. Lamar is used only as a *resolution* API inside already-constructed objects, not as a registration/scanning mechanism (there's no `ServiceRegistry`, `Scan(...)`, or `ConnectImplementationsToTypesClosing` anywhere in this codebase). That would have been a much bigger job; it isn't the case here.
- There are exactly **three independent places** where a class declares its own `IContainer` constructor parameter and a `protected IContainer Container { get; }` property. Every other class that takes `IContainer container` in its constructor is a pass-through — it just forwards `container` to one of these three base classes and never touches it directly. Find these three, fix them correctly, and the pass-through constructors become a mechanical type-swap.

The three root points:
1. `Xpleria.BitFlow/Providers/ReadOnlyDataProvider`4.cs` — base of the entire provider hierarchy (`ReadOnlyDataProvider` → `DataProvider` → `MemoryReadOnlyDataProvider`/`MemoryDataProvider`/`GenericMemoryDataProvider`/`FileDataProvider`/`DbProvider`, etc.). Resolves `TStateProvider` (singleton-shaped, one instance) and `TReceiver` (multiple registrations) in its constructor.
2. `Xpleria.BitFlow/StateProviders/ReadOnlyStateProvider`1.cs` — base of `StateProvider<TDataType>`. Stores the container but **never calls anything on it**.
3. `Xpleria.BitFlow/AddQueueProcessor`4.cs` — standalone class, not part of the provider hierarchy above. Resolves a fresh `TProvider` **on a long-running background thread**, repeatedly, for the lifetime of the process.

Only #3 has a real lifetime-safety issue. Handle it carefully — see §2.

---

## 1. Package changes (do this first, in its own commit)

- `Xpleria.BitFlow/Xpleria.BitFLow.csproj`: remove
  ```xml
  <PackageReference Include="Lamar" Version="$(LamarPkgVer)" />
  ```
  and add
  ```xml
  <PackageReference Include="Microsoft.Extensions.DependencyInjection.Abstractions" Version="$(MicrosoftPkgVer)" />
  ```
  (reuse the existing `$(MicrosoftPkgVer)` property already used for `Microsoft.Extensions.Logging.Abstractions` in the same file, so the version stays centrally managed.)
- `Xpleria.BitFlow.EFCore/Xpleria.BitFLow.EFCore.csproj` needs **no new package reference** — it currently gets `Lamar.IContainer` transitively through its `ProjectReference` to `Xpleria.BitFlow`; once that project no longer exposes `IContainer`, the transitive need disappears on its own.
- The `$(LamarPkgVer)` MSBuild property is defined outside this archive (referenced via `Directory.build.props` → `build/common.prod.props` in the parent repo). Locate that file in the wider repository and remove the property once no `.csproj` references it — grep the whole repo for `LamarPkgVer` and confirm zero hits before deleting it.
- Remove every `using Lamar;` statement — the compiler will point you at all of them once the package reference is gone; don't hunt for them manually.
- **Do not** remove Lamar from the *application/host* project (if one exists elsewhere in the repo) as part of this task unless asked — the host app can keep using Lamar as its actual DI container implementation. The point of this migration is that the **library** no longer requires it, not that the solution can't use it. `IServiceProvider`/`IServiceScopeFactory` are satisfied by Lamar's container just as well as by the built-in one.

---

## 2. Fix root point #1 — `ReadOnlyDataProvider`4.cs`

Current:
```csharp
protected ReadOnlyDataProvider(IContainer container, ILogger<...> logger)
{
    this.Container = container ?? throw new ArgumentNullException(nameof(container));
    this.Logger = logger ?? throw new ArgumentNullException(nameof(logger));
    this.StateProvider = this.Container.GetInstance<TStateProvider>();
    this.Receivers = this.Container.GetAllInstances<TReceiver>();
    ...
}

protected IContainer Container { get; }
protected IReadOnlyList<TReceiver> Receivers { get; }
protected TStateProvider StateProvider { get; }
```

Change to:
```csharp
protected ReadOnlyDataProvider(IServiceProvider serviceProvider, ILogger<...> logger)
{
    this.ServiceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
    this.Logger = logger ?? throw new ArgumentNullException(nameof(logger));
    this.StateProvider = this.ServiceProvider.GetRequiredService<TStateProvider>();
    this.Receivers = this.ServiceProvider.GetServices<TReceiver>().ToList();
    ...
}

protected IServiceProvider ServiceProvider { get; }
protected IReadOnlyList<TReceiver> Receivers { get; }
protected TStateProvider StateProvider { get; }
```

Notes:
- `IContainer.GetInstance<T>()` → `IServiceProvider.GetRequiredService<T>()` (extension method on `Microsoft.Extensions.DependencyInjection`, add `using Microsoft.Extensions.DependencyInjection;`). `GetRequiredService` throws if nothing is registered, matching Lamar's `GetInstance` behavior (which also throws) — this is a faithful behavior-preserving swap, not just a rename.
- `IContainer.GetAllInstances<T>()` → `IServiceProvider.GetServices<T>()`. This returns `IEnumerable<T>`, not `IReadOnlyList<T>` — add `.ToList()` (needs `using System.Linq;`) to keep the `Receivers` property's existing type. Multiple `services.AddScoped<TReceiver, ConcreteReceiverA>(); services.AddScoped<TReceiver, ConcreteReceiverB>();`-style registrations are picked up by `GetServices<T>()` exactly the way Lamar's `GetAllInstances<T>()` picked them up — no change needed on the registration side (see §0).
- Rename **every** occurrence of the `Container` property and `container` parameter across the codebase to `ServiceProvider`/`serviceProvider` for consistency — don't leave some classes saying `Container` and others `ServiceProvider`. This includes every pass-through constructor identified in §4.
- `DbProvider`4/5/6.cs`'s `protected TTable EntityTable => this.Container.GetInstance<TTable>();` inherits this property from `DataProvider` → `ReadOnlyDataProvider`, so it becomes `this.ServiceProvider.GetRequiredService<TTable>()` automatically once you do the rename — you don't need to hunt this down as a separate case, but do verify it compiles and still resolves a **fresh** `TTable` per property access (i.e., don't accidentally cache it in a field — the point of it being a property, not a constructor-assigned field, is that it resolves fresh each time, presumably because `TTable`/the underlying `DbContext` is registered `Transient` or `Scoped` and each operation wants a clean unit of work). Confirm the DI registration lifetime for `TTable`/`TDbContext` in the consuming app matches this expectation — if it's `Scoped` and `ReadOnlyDataProvider` itself is also `Scoped` with the same `IServiceProvider` instance, this is safe. Flag it rather than silently changing it if you find `ReadOnlyDataProvider` (or its derived provider classes) registered as `Singleton` anywhere — resolving a scoped `TTable` from a singleton's captured `IServiceProvider` is the unsafe pattern described in §3, and the fix there is the same fix you'd apply here.

---

## 3. Fix root point #3 — `AddQueueProcessor`4.cs` (the one with an actual bug to fix, not just rename)

Current:
```csharp
public AddQueueProcessor(IContainer container, ILogger<...> logger)
{
    this.Container = container ?? throw new ArgumentNullException(nameof(container));
    this.Logger = logger ?? throw new ArgumentNullException(nameof(logger));
    this.Provider = this.Container.GetInstance<TProvider>();
    this.StateProvider = this.Container.GetInstance<TStateProvider>();
    this.StartQueueProcessorTask();
}

protected virtual void QueueProcessor()
{
    this.Provider = this.Container.GetInstance<TProvider>();
    ... // long-running loop, re-resolves nothing else, uses this.Provider for the rest of the process's life
}
```

**Why a naive swap is dangerous here:** `QueueProcessor()` runs on a dedicated long-running background thread (`Task.Factory.StartNew(..., TaskCreationOptions.LongRunning)`) that outlives whatever request or scope the `AddQueueProcessor` was originally constructed within. If `TProvider` (or anything it depends on, such as a `DbContext`) is registered `Scoped`, resolving it once from an `IServiceProvider` captured at construction time — and then holding onto that resolved instance for the rest of the process's life — is the classic **captive dependency** bug: you end up using a `DbContext` (or other scoped service) long after the scope it belongs to should have ended, which in ASP.NET Core with scope validation enabled will throw at resolution time, and without validation enabled will silently share/corrupt state across what should be independent units of work. The fact that the original code re-resolves `this.Provider` a second time at the top of `QueueProcessor()` (in addition to the constructor) suggests the original author was already uneasy about staleness here — this migration is the right moment to fix it properly rather than carry the same risk forward under a different type name.

**The correct fix:** inject `IServiceScopeFactory` instead of a service provider, and create a fresh scope every time the queue actually flushes, disposing it immediately after:

```csharp
public AddQueueProcessor(IServiceScopeFactory scopeFactory, ILogger<...> logger)
{
    this.ScopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
    this.Logger = logger ?? throw new ArgumentNullException(nameof(logger));

    // StateProvider is expected to be a singleton-lifetime, in-memory, thread-safe
    // component (see StateProvider's ExecuteThreadSafe), so it's safe to resolve once
    // from the root provider — confirm this assumption against the app's DI registrations
    // before relying on it; if StateProvider is ever registered Scoped, it needs the same
    // per-scope treatment as TProvider below.
    this.StateProvider = this.ScopeFactory.CreateScope().ServiceProvider.GetRequiredService<TStateProvider>();

    this.StartQueueProcessorTask();
}

protected IServiceScopeFactory ScopeFactory { get; }

protected virtual void QueueProcessor()
{
    var dataList = new List<TDataType>();
    while (!this.cancellationTokenSource.Token.IsCancellationRequested && this.cancellationToken?.IsCancellationRequested != true)
    {
        if (this.AddQueueWaitHandle.WaitOne(this.AddQueueWaitTime))
        {
            this.AddQueueWaitHandle.Reset();
        }

        if (!this.AddQueue.IsEmpty)
        {
            while (this.AddQueue.TryDequeue(out var data))
            {
                dataList.Add(data);
            }

            using var scope = this.ScopeFactory.CreateScope();
            var provider = scope.ServiceProvider.GetRequiredService<TProvider>();
            provider.AddRange(dataList);
            dataList.Clear(); // NB: also missing in the original — dataList was never cleared, so it re-added every previously-flushed item on every subsequent flush. Fix this in the same change since you're already rewriting this method body.
        }
    }
}
```

Also remove the public/protected `Provider` property entirely if nothing outside `QueueProcessor()` reads it (check first — `Flush()` and `EnqueueAdd()` in the current file don't reference it, only `QueueProcessor()` does). If something else does depend on reading `this.Provider` between flushes, keep the property but make it resolve through a scope the same way, and make sure the scope is disposed appropriately (don't leak one scope per read).

If this migration lands alongside the async migration (see the companion playbook), do the `IServiceScopeFactory` conversion **and** the `Channel<T>`-based queue conversion in the same pass rather than two separate ones — they touch the same method body.

---

## 4. Fix root point #2 — `ReadOnlyStateProvider`1.cs` / `StateProvider`1.cs`

Current:
```csharp
public class ReadOnlyStateProvider<TDataType>(IContainer container, ILogger<...> logger)
    : StateProvider, IReadOnlyStateProvider<TDataType>
{
    protected IContainer Container { get; } = container;
    protected ILogger Logger { get; } = logger;
    ...
}
```

`container` is stored and never used anywhere in either class — no `GetInstance`, no `GetAllInstances`, nothing. This is the best outcome of the three: **delete the parameter rather than retype it.**
```csharp
public class ReadOnlyStateProvider<TDataType>(ILogger<...> logger)
    : StateProvider, IReadOnlyStateProvider<TDataType>
{
    protected ILogger Logger { get; } = logger;
    ...
}
```
This is a public constructor signature change (removing a parameter), so:
1. Update every derived/pass-through class that forwards a container into `StateProvider<TDataType>`/`ReadOnlyStateProvider<TDataType>` to drop the argument too.
2. Update the DI registration for `StateProvider`/`ReadOnlyStateProvider` implementations wherever they're registered (in the consuming app, not in this archive) to match the new constructor.
3. Grep the whole repo for `new ReadOnlyStateProvider` / `new StateProvider<` and any place that manually constructs one (rather than letting DI do it) to catch call sites the compiler might not flag if reflection-based construction is used anywhere.

Don't do this same "just delete it" move for root points #1 or #3 — their container/service-provider parameter is genuinely used. Verify usage with a grep for `this.Container.` / `this.ServiceProvider.` inside each specific class before deciding to keep or drop the parameter; don't assume based on this document alone that a class you haven't checked falls into the "unused" category.

---

## 5. Mechanical pass-through updates

Every remaining file below only forwards `IContainer container` to a base constructor and never calls anything on it directly. For each, do a pure type/name swap — `IContainer container` → `IServiceProvider serviceProvider` (or, if the file is in the `StateProvider` family per §4, drop the parameter instead) — and update the `using` statements:

```
Xpleria.BitFlow/Providers/DataProvider`2.cs
Xpleria.BitFlow/Providers/DataProvider`3.cs
Xpleria.BitFlow/Providers/DataProvider`4.cs
Xpleria.BitFlow/Providers/ReadOnlyDataProvider`2.cs
Xpleria.BitFlow/Providers/ReadOnlyDataProvider`3.cs
Xpleria.BitFlow/Providers/MemoryDataProvider`2.cs
Xpleria.BitFlow/Providers/MemoryDataProvider`3.cs
Xpleria.BitFlow/Providers/MemoryDataProvider`4.cs
Xpleria.BitFlow/Providers/MemoryDataProvider`5.cs
Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider`2.cs
Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider`3.cs
Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider`4.cs
Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider`5.cs   (also fixes the one direct GetInstance<TDataStore> call here — see below)
Xpleria.BitFlow/Providers/GenericMemoryDataProvider`2.cs
Xpleria.BitFlow/Providers/GenericMemoryDataProvider`3.cs
Xpleria.BitFlow/Providers/GenericMemoryDataProvider`4.cs
Xpleria.BitFlow/Providers/GenericMemoryDataProvider`5.cs
Xpleria.BitFlow/Providers/FileDataProvider`2.cs
Xpleria.BitFlow/Providers/FileDataProvider`3.cs
Xpleria.BitFlow/Providers/FileDataProvider`4.cs
Xpleria.BitFlow/Providers/FileDataProvider`5.cs
Xpleria.BitFlow.EFCore/Providers/DbProvider`4.cs
Xpleria.BitFlow.EFCore/Providers/DbProvider`5.cs
Xpleria.BitFlow.EFCore/Providers/DbProvider`6.cs
Xpleria.BitFlow.EFCore/EntityTable`3.cs
```

One file in this list has a second, direct resolution call beyond the pass-through: `MemoryReadOnlyDataProvider`5.cs` does
```csharp
: base(container, logger) => this.DataStore = this.Container.GetInstance<TDataStore>();
```
which becomes
```csharp
: base(serviceProvider, logger) => this.DataStore = this.ServiceProvider.GetRequiredService<TDataStore>();
```
`EntityTable`3.cs` similarly has its own direct call: `protected virtual TDbContext GetDbContext() => this.Container.GetInstance<TDbContext>();` → `this.ServiceProvider.GetRequiredService<TDbContext>();`.

---

## 6. Verification

1. `grep -rn "Lamar\|IContainer" --include=*.cs .` from the solution root returns **zero** results outside of any test-double/mock class you may add for testing purposes (a fake `IServiceProvider` is fine; a reference to real Lamar types is not).
2. `grep -rn "LamarPkgVer" .` returns zero results (see §1).
3. Build the whole solution. Any compile error is either a missed pass-through file (§5) or a missed call site depending on the `StateProvider` constructor change (§4) — there should be no other category of error, since no interface changed.
4. Confirm `Microsoft.Extensions.DependencyInjection.Abstractions` (not the full `Microsoft.Extensions.DependencyInjection` package, which pulls in the concrete built-in container) is what's referenced in `Xpleria.BitFlow.csproj` — the library should depend only on the abstractions, not on any specific container implementation, including Microsoft's own.
5. Run the existing test suite. If none exists, add at minimum a test that registers a `TReceiver` twice in a plain `ServiceCollection` and confirms a provider under test sees both via its `Receivers` property — this is the one behavior (`GetAllInstances` → `GetServices`) most likely to silently regress if a registration lifetime mismatch slips through.
6. Specifically exercise `AddQueueProcessor` under a test that registers `TProvider` as `Scoped` and confirms the background loop doesn't throw and doesn't hold a single `TProvider` instance across two separate flush cycles — this is the regression test for §3.

---

## Definition of done

- [ ] No `.csproj` in the solution references the `Lamar` package (except, optionally, a host/application project not covered by this migration).
- [ ] No `.cs` file contains `using Lamar;` or the `IContainer` type.
- [ ] `Xpleria.BitFlow.csproj` references `Microsoft.Extensions.DependencyInjection.Abstractions` directly.
- [ ] `ReadOnlyDataProvider`4.cs` resolves via `IServiceProvider.GetRequiredService`/`GetServices`, renamed consistently to `ServiceProvider` everywhere it's inherited.
- [ ] `StateProvider`/`ReadOnlyStateProvider` no longer take a container/service-provider parameter at all (§4).
- [ ] `AddQueueProcessor`4.cs` resolves `TProvider` through a fresh `IServiceScopeFactory`-created scope on every queue flush, not once at construction (§3), and the `dataList.Clear()` bug identified in the same method is fixed in the same commit.
- [ ] All 24 pass-through files in §5 are updated and consistently named.
- [ ] Full solution builds; existing tests pass; the two new tests from §6.5–6.6 are added and pass.
- [ ] `$(LamarPkgVer)` MSBuild property removed from the parent build props once confirmed unused anywhere in the repo.
