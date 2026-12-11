# Provider and StateProvider flow: tracing `AddAsync`

> **Status note (2026-12-11):** receiver notification below describes the code before ordered
> background delivery. Receivers are now queued on the state provider and delivered outside the
> gate; see `docs/04-data-provider-model/00-index.md`, "Receiver notifications". The state-provider
> notification and the gate trace are unchanged.

This traces a mutation call, `AddAsync`, through the in-memory provider stack
(`ReadOnlyDataProvider`4.cs` → `DataProvider`4.cs` → `MemoryReadOnlyDataProvider`5.cs`
→ `MemoryDataProvider`5.cs` / `GenericMemoryDataProvider`5.cs`), the `StateProvider`
`SemaphoreSlim` gate, and receiver notification. Every hop below is a direct quote
from the cited file/line, not a paraphrase.

## Hop 0 — abstract declaration

`ReadOnlyDataProvider<TKey,TDataType,TReceiver,TStateProvider>` declares the contract
but has no body:

```csharp
// src/Xpleria.BitFlow/Providers/ReadOnlyDataProvider`4.cs:74
public abstract Task<TKey> AddAsync(TDataType dataObject, CancellationToken cancellationToken = default);
```

`DataProvider<TKey,TDataType,TReceiver,TStateProvider>` (adds write operations) does
not override `AddAsync` itself — it only adds `DeleteAsync`/`GetOneAsync`/`UpdateAsync`
(`src/Xpleria.BitFlow/Providers/DataProvider`4.cs:38,41,44`); `AddAsync` is implemented
further down the hierarchy.

## Hop 1 — `MemoryReadOnlyDataProvider<...>.AddAsync` acquires the gate

```csharp
// src/Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider`5.cs:53-62
public override async Task<TKey> AddAsync(TDataType dataObject, CancellationToken cancellationToken = default)
{
    return await this.StateProvider.ExecuteThreadSafeAsync(
        async () =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return await this.AddInternalAsync(dataObject, cancellationToken).ConfigureAwait(false);
        },
        cancellationToken).ConfigureAwait(false);
}
```

`cancellationToken` is captured by the lambda and passed again as
`ExecuteThreadSafeAsync`'s second argument — so the token both gates entry to the
semaphore wait (hop 2) and is re-checked once inside the gate. `ConfigureAwait(false)`
is applied to both the inner `AddInternalAsync` await and the outer
`ExecuteThreadSafeAsync` await. `MemoryDataProvider<...>` and
`GenericMemoryDataProvider<...>` override `AddAsync` identically
(`MemoryDataProvider`5.cs:43-49`, `GenericMemoryDataProvider`5.cs:44-50`) — same gate
call, same token threading, same `ConfigureAwait(false)` pattern.

## Hop 2 — `StateProvider.ExecuteThreadSafeAsync<TReturn>`: the `SemaphoreSlim` gate

```csharp
// src/Xpleria.BitFlow/StateProviders/StateProvider.cs:63-81
public async Task<TReturn> ExecuteThreadSafeAsync<TReturn>(Func<Task<TReturn>> func, CancellationToken cancellationToken = default)
{
    if (this.gateHeld.Value)
    {
        return func is null ? default! : await func().ConfigureAwait(false);
    }

    await this.gate.WaitAsync(cancellationToken).ConfigureAwait(false);
    try
    {
        this.gateHeld.Value = true;
        return func is null ? default! : await func().ConfigureAwait(false);
    }
    finally
    {
        this.gateHeld.Value = false;
        this.gate.Release();
    }
}
```

`gate` is a `SemaphoreSlim(1, 1)` field (`StateProvider.cs:18`); `gateHeld` is an
`AsyncLocal<bool>` (`StateProvider.cs:19`). The token is passed straight into
`this.gate.WaitAsync(cancellationToken)`, so a cancellation requested while waiting for
the semaphore is observed immediately, not just inside the critical section.

**Reentrancy guard**: `SemaphoreSlim` is not reentrant (unlike the `Monitor`-based
`lock` it replaced per `CHANGELOG.md:57`). The `if (this.gateHeld.Value)` check at the
top short-circuits the semaphore entirely when the current logical call chain already
holds the gate — this is the "reentrancy guard" referenced in `CHANGELOG.md:57`
(*"a nested call made from within the gate on the same logical flow ... would
deadlock; a reentrancy guard restores the previous Monitor semantics"*) and is proven
by `AsyncMigrationRegressionTests.StateProvider_NestedExecuteThreadSafeGeneric_DoesNotDeadlock`
(`test/Xpleria.BitFlow.UnitTests/AsyncMigrationRegressionTests.cs:48-59`), which asserts
a nested `ExecuteThreadSafeAsync` call completes within a 5-second deadlock timeout.
`AsyncLocal<bool>` means the flag correctly flows across `await` continuations within
one logical call chain but is **not** shared across unrelated concurrent calls, so two
independent callers still serialize on the real semaphore.

## Hop 3 — `AddInternalAsync`: store write, state notification, receiver notification

```csharp
// src/Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider`5.cs:129-141
protected virtual async Task<TKey> AddInternalAsync(TDataType dataObject, CancellationToken cancellationToken)
{
    var id = this.AddToStore(dataObject);
    await this.StateProvider.AddedAsync(dataObject, cancellationToken).ConfigureAwait(false);

    // TODO: Move receiver notification to a separate long running task.
    foreach (var receiver in this.Receivers)
    {
        await receiver.AddedAsync(dataObject, cancellationToken).ConfigureAwait(false);
    }

    return id;
}
```

`AddToStore` (line 177-187) is a synchronous `ConcurrentDictionary` write — no await
needed because `DataStore<TKey,TValue>` is a pure in-memory structure
(`src/Xpleria.BitFlow/Stores/DataStore`2.cs:16`, `: ConcurrentDictionary<TKey, TValue>`).
`StateProvider.AddedAsync` runs **inside** the gate (it's called from within
`AddInternalAsync`, itself invoked inside `ExecuteThreadSafeAsync`'s lambda) — since
`ReadOnlyStateProvider<T>.AddedAsync`'s default body is `Task.CompletedTask`
(`ReadOnlyStateProvider`1.cs:38`) this does not itself re-enter the gate, but a derived
state provider override that calls back into a gated provider method would, and that
exact scenario is why the reentrancy guard in Hop 2 exists.

Receiver notification is a plain sequential `foreach` + `await`, each iteration
`ConfigureAwait(false)`'d — there is a live `TODO` at line 134 proposing to move this
off the critical path, but it has **not** been done; receivers are still notified
synchronously (relative to the caller) and inside the gate.

## CancellationToken: threaded through every hop, never dropped

| Hop | Token flow |
|---|---|
| Public `AddAsync` | parameter → passed to `ExecuteThreadSafeAsync(..., cancellationToken)` and captured by lambda |
| `ExecuteThreadSafeAsync` | passed to `this.gate.WaitAsync(cancellationToken)` |
| Lambda body | `cancellationToken.ThrowIfCancellationRequested()` then passed to `AddInternalAsync(dataObject, cancellationToken)` |
| `AddInternalAsync` | passed to `StateProvider.AddedAsync(dataObject, cancellationToken)` and to every `receiver.AddedAsync(dataObject, cancellationToken)` |

No hop in this chain drops the token. The same pattern holds for `DeleteInternalAsync`
and `UpdateInternalAsync` in `MemoryDataProvider`5.cs:88-108,120-139` and
`GenericMemoryDataProvider`5.cs:88-108,136-156`, both of which also carry a
"Receiver notification is deliberately sequential ... Do not switch to Task.WhenAll"
comment (`MemoryDataProvider`5.cs:100-101,131-132`;
`GenericMemoryDataProvider`5.cs:100-101,148-149`) — this is the ordering-preservation
comment the review asked to locate; see file 3 for why `AddQueueProcessor` depends on
that ordering.

## `ConfigureAwait(false)`: consistent, no exceptions found

Every `await` in the four files traced above (`ReadOnlyDataProvider`4.cs`,
`DataProvider`4.cs`, `MemoryReadOnlyDataProvider`5.cs`, `MemoryDataProvider`5.cs`,
`GenericMemoryDataProvider`5.cs`) ends in `.ConfigureAwait(false)`. A repo-wide grep
for `await ` without `ConfigureAwait` on the same statement in `src/` turned up only
multi-line calls where `.ConfigureAwait(false)` sits on a later line of the same
statement (verified individually for each hit) — there is no genuine omission.
