# EntityTable / DbProvider / AddQueueProcessor async flow

## Part 1 — `EntityTable<TKey,TEntity,TDbContext>`: hooks and CRUD

`EntityTable.AddAsync` calls the `AddHookAsync` extensibility point before touching
the `DbSet`:

```csharp
// src/Xpleria.BitFlow.EFCore/EntityTable`3.cs:40-47
public virtual async Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
{
    cancellationToken.ThrowIfCancellationRequested();
    if (entity is not null && await this.AddHookAsync(entity, cancellationToken).ConfigureAwait(false))
    {
        this.GetDbContext().Add(entity);
    }
}
```

`AddHookAsync`'s default implementation is `protected virtual Task<bool> AddHookAsync(TEntity
entity, CancellationToken cancellationToken = default) => Task.FromResult(true);`
(`EntityTable`3.cs:203`). All five hooks (`AddHookAsync`, `AddRangeHookAsync`,
`DeleteHookAsync`, `GetHookAsync`, `UpdateHookAsync`, lines 203-230) follow the same
shape: `Task<T>`-returning, `CancellationToken` last, default body a completed task.
This directly contradicts the stale claim in
`agent-docs/01-lore/02-async-migration/0020-async-migration-progress.md:140` that hooks are still
`protected virtual bool`/`TEntity` — the live source shows them already async.

`DeleteAsync` resolves the `DbContext` **once** and reuses it for both the lookup and
the mutation:

```csharp
// src/Xpleria.BitFlow.EFCore/EntityTable`3.cs:69-95
var context = this.GetDbContext();
var entity = await context.Set<TEntity>()
    .IgnoreQueryFilters()
    .SingleOrDefaultAsync(e => id.Equals(e.Id), cancellationToken)
    .ConfigureAwait(false);
...
context.Set<TEntity>().Remove(entity);
```

This matches the fix recorded in `CHANGELOG.md:71` ("`EntityTable.DeleteAsync` now
reuses the single `DbContext` it resolved instead of resolving the context a second
time") — verified true in the live file.

`GetAllAsync` is the `IAsyncEnumerable<TEntity>` streaming member, decorated with
`[EnumeratorCancellation]` and feeding every entity through `GetHookAsync` before
yielding:

```csharp
// src/Xpleria.BitFlow.EFCore/EntityTable`3.cs:98-122
public virtual async IAsyncEnumerable<TEntity> GetAllAsync(
    QueryOptions<TEntity>? options = null,
    [EnumeratorCancellation] CancellationToken cancellationToken = default)
{
    ...
    await foreach (var entity in query.AsAsyncEnumerable().WithCancellation(cancellationToken).ConfigureAwait(false))
    {
        if (options.Predicate is null || options.Predicate(entity))
        {
            yield return await this.GetHookAsync(entity, cancellationToken).ConfigureAwait(false);
        }
    }
}
```

`GetDbContext()` is resolved **per call**, not captured at construction:

```csharp
// src/Xpleria.BitFlow.EFCore/EntityTable`3.cs:195-197
protected virtual TDbContext GetDbContext() => this.Container.GetInstance<TDbContext>();
```

## Part 2 — `DbProvider<...>`: wrapping `EntityTable` behind the provider gate

`DbProvider<TKey,TDataType,TEntity,TTable,TReceiver,TStateProvider>` extends
`DataProvider<...>` and resolves its `EntityTable` the same way — **per access, via a
property getter, not captured in the constructor**:

```csharp
// src/Xpleria.BitFlow.EFCore/Providers/DbProvider`6.cs:44-45
/// <summary>Gets the entity table.</summary>
protected TTable EntityTable => this.Container.GetInstance<TTable>();
```

This is the captive-dependency avoidance pattern the review asked about: because
`EntityTable` is resolved fresh from `this.Container` on every access rather than
injected once into a field, a scoped `DbContext` (resolved inside `EntityTable.GetDbContext()`,
itself per-call per Part 1) can never be captured and outlive its intended scope by a
singleton-lifetime `DbProvider`. Contrast this with `ReadOnlyDataProvider`4.cs:47`
(`this.StateProvider = this.Container.GetInstance<TStateProvider>();`), which **does**
capture at construction time — appropriate there because state providers are meant to
be long-lived, stateful singletons for the data type, not per-operation scoped
resources like a `DbContext`.

`AddAsync` wraps `AddInternalAsync` in the same `StateProvider.ExecuteThreadSafeAsync`
gate used by the in-memory stack:

```csharp
// src/Xpleria.BitFlow.EFCore/Providers/DbProvider`6.cs:48-51
public override async Task<TKey> AddAsync(TDataType model, CancellationToken cancellationToken = default) =>
    await this.StateProvider.ExecuteThreadSafeAsync(
        async () => (await this.AddInternalAsync(model, cancellationToken).ConfigureAwait(false)).Id,
        cancellationToken).ConfigureAwait(false);
```

`AddInternalAsync` chains `EntityTable.AddAsync` → `EntityTable.SaveChangesAsync` →
re-read the saved entity → map → `StateProvider.AddedAsync` → sequential receiver
loop, every step `ConfigureAwait(false)`'d and carrying `cancellationToken`:

```csharp
// src/Xpleria.BitFlow.EFCore/Providers/DbProvider`6.cs:157-176
protected virtual async Task<TEntity> AddInternalAsync(TDataType dataObject, CancellationToken cancellationToken)
{
    var entity = this.Map(dataObject);
    await this.EntityTable.AddAsync(entity, cancellationToken).ConfigureAwait(false);
    if (await this.EntityTable.SaveChangesAsync(cancellationToken).ConfigureAwait(false) == 0)
    {
        throw new ApplicationException("Unable to add data model to database");
    }

    entity = await this.EntityTable.GetOneAsync(entity.Id, cancellationToken: cancellationToken).ConfigureAwait(false)
        ?? throw new ApplicationException($"Unable to find added entity with ID: {entity.Id}");
    dataObject = this.Map(entity);
    await this.StateProvider.AddedAsync(dataObject, cancellationToken).ConfigureAwait(false);
    foreach (var receiver in this.Receivers)
    {
        await receiver.AddedAsync(dataObject, cancellationToken).ConfigureAwait(false);
    }

    return entity;
}
```

Note `this.EntityTable` is accessed twice here (`AddAsync`, `SaveChangesAsync`) — each
access re-resolves `TTable` from the container per the property getter above, so if
the registered lifetime for `TTable`/`TDbContext` is scoped-per-request this still
behaves correctly rather than silently reusing a stale captured context.

## Part 3 — `AddQueueProcessor<TKey,TDataType,TProvider,TStateProvider>`

### Construction: provider resolved eagerly, consumer started immediately

```csharp
// src/Xpleria.BitFlow/AddQueueProcessor`4.cs:46-54
public AddQueueProcessor(IContainer container, ILogger<AddQueueProcessor<TKey, TDataType, TProvider, TStateProvider>> logger)
{
    this.Container = container ?? throw new ArgumentNullException(nameof(container));
    this.Logger = logger ?? throw new ArgumentNullException(nameof(logger));
    this.Provider = this.Container.GetInstance<TProvider>();
    this.StateProvider = this.Container.GetInstance<TStateProvider>();

    this.queueProcessorTask = Task.Run(this.QueueProcessorAsync);
}
```

`TProvider` is resolved **twice**: once in the constructor (line 50) and again inside
the background loop itself:

```csharp
// src/Xpleria.BitFlow/AddQueueProcessor`4.cs:141-143
this.Provider = this.Container.GetInstance<TProvider>();
```

This is a constructor-time resolve for the field's initial value, re-resolved once
more when the long-running consumer task actually starts running (it may start on a
different thread/pool slot than the constructor). There is no per-flush re-resolution
inside the batching loop itself (`QueueProcessorAsync`, lines 139-187) — `this.Provider`
is captured once at task start and reused for every `WriteBatchAsync` call for the
lifetime of the processor; this is a long-lived captive reference, appropriate because
`AddQueueProcessor` is itself meant to be a long-lived background component, not scoped
per operation.

### Per-flush batching

```csharp
// src/Xpleria.BitFlow/AddQueueProcessor`4.cs:146-174
while (await this.addQueue.Reader.WaitToReadAsync(this.cancellationTokenSource.Token).ConfigureAwait(false))
{
    dataList.Clear();
    while (this.addQueue.Reader.TryRead(out var data))
    {
        dataList.Add(data);
        if (dataList.Count >= this.AddQueueBufferLength) { break; }
    }
    if (dataList.Count == 0) { continue; }
    if (dataList.Count < this.AddQueueBufferLength && this.AddQueueWaitTime > 0)
    {
        await Task.Delay(this.AddQueueWaitTime, this.cancellationTokenSource.Token).ConfigureAwait(false);
        while (this.addQueue.Reader.TryRead(out var more)) { dataList.Add(more); }
    }
    await this.WriteBatchAsync(dataList).ConfigureAwait(false);
}
```

`WriteBatchAsync` calls `this.Provider.AddRangeAsync(dataList, this.cancellationTokenSource.Token)`
(`AddQueueProcessor`4.cs:290`) — i.e. the batch write goes through `AddRangeAsync`,
which (for the in-memory stack) is itself gated by `StateProvider.ExecuteThreadSafeAsync`
(`MemoryReadOnlyDataProvider`5.cs:65-74`), so queue-flushed batches and direct
`AddAsync` calls from other callers correctly serialize against each other through the
same semaphore.

### `SetCancellationToken`: linking an external token to the internal source

```csharp
// src/Xpleria.BitFlow/AddQueueProcessor`4.cs:125-131
public void SetCancellationToken(CancellationToken cancellationToken)
{
    this.cancellationRegistration.Dispose();
    this.cancellationRegistration = cancellationToken.CanBeCanceled
        ? cancellationToken.Register(static state => ((CancellationTokenSource)state!).Cancel(), this.cancellationTokenSource)
        : default;
}
```

This registers a callback that cancels the *internal* `cancellationTokenSource` when
the *external* token fires, so a pending `WaitToReadAsync`, `Task.Delay`, or batch
write is interrupted promptly rather than only noticed between batches — proven by
`AsyncMigrationRegressionTests.AddQueueProcessor_SetCancellationToken_IsHonouredPromptly`
(`test/Xpleria.BitFlow.UnitTests/AsyncMigrationRegressionTests.cs:150-188`), which
asserts the whole dispose completes in under 5 seconds after the external token is
cancelled, against a provider that otherwise hangs until cancelled.

### Shutdown: `Flush()` then drain-with-timeout, then abort

```csharp
// src/Xpleria.BitFlow/AddQueueProcessor`4.cs:194-216
protected virtual async ValueTask DisposeAsyncCore()
{
    this.Flush();
    try
    {
        await this.AwaitDrainOrAbortAsync().ConfigureAwait(false);
    }
    catch (OperationCanceledException) { }
    catch (Exception e) { this.Logger.LogError(e, "The queue processor task faulted during shutdown. {message}", e.Message); }

    this.queueProcessorTask = null;
    await this.cancellationRegistration.DisposeAsync().ConfigureAwait(false);
    this.cancellationTokenSource.Dispose();
}
```

`Flush()` (`AddQueueProcessor`4.cs:100-109`) calls `this.addQueue.Writer.TryComplete()`,
which makes the channel's reader loop exit naturally once drained — the token is *not*
cancelled up front, so a well-behaved batch write still gets to run.
`AwaitDrainOrAbortAsync` (`AddQueueProcessor`4.cs:239-278`) races the consumer task
against `Task.Delay(this.DrainTimeout)` twice (once to request cancellation, once more
to observe the abort), and if the consumer still hasn't stopped it logs a warning and
gives up waiting without blocking disposal indefinitely — the
`DrainTimeout`-bounded backstop the review asked about. `IAsyncDisposable.DisposeAsync`
itself (`AddQueueProcessor`4.cs:93-97`) calls `DisposeAsyncCore` then
`GC.SuppressFinalize(this)`, the standard `IAsyncDisposable` pattern. Disposal order:
flush → await-drain-or-abort → null out the task reference → dispose the cancellation
*registration* → dispose the cancellation *token source* — registration before source
is the correct order (disposing the source first while a registration still points at
it is undefined/unsafe).
