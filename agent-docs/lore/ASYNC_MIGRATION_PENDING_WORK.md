> **Status: superseded.** Every gap this audit found (hooks, soft-delete query filter,
> analyzers, SQLite integration test) is closed as of CHANGELOG `[0.2.0]` — re-verified
> 2026-10-26, see `agent-docs/README.md`. The one item that is genuinely still open
> (§ "Residual sync-shaped API" — reconciling `ExecuteQueryAsync` between the two
> abstractions) now lives in `agent-docs/overload-options-refactor/`, not here.

I'll read the migration playbook first, then verify against the actual code state. 

Read [](file:///d%3A/Desk/Workspace/CS/Libs/Xpleria.BitFlow/ASYNC_MIGRATION_PLAYBOOK.md)

Now let me verify the actual state of the code against the playbook. 

Audit async migration state

The subagent hit a credit limit, so I'll do the audit directly. 

Searched for files matching `**/src/**/*.cs`, 64 matches

Searched for regex `Async\s*\(` (`**/src/Xpleria.BitFlow.Abstractions/**`), 200 results

Bin output is polluting searches. Let me read the actual source files. 

Read [](file:///d%3A/Desk/Workspace/CS/Libs/Xpleria.BitFlow/src/Xpleria.BitFlow/StateProviders/StateProvider.cs)

Read [](file:///d%3A/Desk/Workspace/CS/Libs/Xpleria.BitFlow/src/Xpleria.BitFlow/AddQueueProcessor%604.cs#1-1), lines 1 to 120

Read [](file:///d%3A/Desk/Workspace/CS/Libs/Xpleria.BitFlow/src/Xpleria.BitFlow.Abstractions/Stores/IDataStore%602.cs)

Read [](file:///d%3A/Desk/Workspace/CS/Libs/Xpleria.BitFlow/src/Xpleria.BitFlow.Abstractions/IAddQueueProcessor%601.cs)

Phases A and C look done. Now checking Phase B (EFCore.Abstractions) and Phase D (EntityTable). 

Searched for regex `^\s*(public|protected|private|internal).*\((?!.*\bbase\b)` (``**/src/Xpleria.BitFlow.EFCore/EntityTable`3.cs``), 17 results

Read [](file:///d%3A/Desk/Workspace/CS/Libs/Xpleria.BitFlow/src/Xpleria.BitFlow.EFCore.Abstractions/IEntityTable%602.cs)

Read [](file:///d%3A/Desk/Workspace/CS/Libs/Xpleria.BitFlow/src/Xpleria.BitFlow.EFCore.Abstractions/Config/QueryOptions%601.cs)

Now let me check the remaining items: hooks async-ness, query filter, blocking calls, analyzers, tests, and versioning. 

Searched for regex `\.Result\b|\.Wait\(\)|GetAwaiter\(\)\.GetResult\(\)|async void|HasQueryFilter|TODO\(async-migration\)` (`**/src/**`), no results

Searched for regex `Task\.Run\(|lock \(|Thread\.Sleep` (`**/src/**`), 1 result

Read [](file:///d%3A/Desk/Workspace/CS/Libs/Xpleria.BitFlow/src/Directory.build.props)

Read [](file:///d%3A/Desk/Workspace/CS/Libs/Xpleria.BitFlow/build/common.prod.props)

Searched for files matching `**/test/**/*.{cs,csproj}`, 7 matches

Searched for regex `\[Fact\]|\[Theory\]|async Task|public void |Testcontainers|Sqlite` (`**/test/**`), 35 results

Searched for regex `AbortSignal|registerHubMethod` (`**/src/xpleria-bit-flow/**`), 1 result

Searched for regex `CHANGELOG|changelog` (`**/*.md`), 2 results

Searched for regex `CA2007|CA1849|VSTHRD|WarningsAsErrors|EnforceCodeStyleInBuild|TreatWarningsAsErrors` (`**/{.editorconfig,*.props,*.csproj,*.targets}`), 4 results

Searched for regex `ConcurrentDictionary|class Hub|: Hub<` (`**/src/**`), 1 result

Read [](file:///d%3A/Desk/Workspace/CS/Libs/Xpleria.BitFlow/build/common.props)

Let me verify the build state and check the remaining EFCore provider. 

Searched for regex `public|protected|private` (``**/src/Xpleria.BitFlow.EFCore/Providers/DbProvider`6.cs``), 20 results

Ran terminal command: dotnet build -c Debug -v q --nologo 2>&1 | Select-Object -Last 30

Solution builds clean. Let me run the tests and check the TypeScript client. 

Ran terminal command: dotnet test --nologo -v q 2>&1 | Select-Object -Last 20

Read [](file:///d%3A/Desk/Workspace/CS/Libs/Xpleria.BitFlow/src/xpleria-bit-flow/src/services/data.service.ts#1-1), lines 1 to 60

Searched for text `Project` (`**/Xpleria.BitFlow.slnx`), 10 results

Searched for regex `File\.|Stream|async|Async` (``**/src/Xpleria.BitFlow/Providers/FileDataProvider`5.cs``), 30 results

Searched for regex `File\.Copy|File\.Delete|File\.Read|File\.Write|new FileStream|Stream` (``**/src/Xpleria.BitFlow/Providers/FileDataProvider`5.cs``), no results

Searched for regex `Task|Async` (`**/src/Xpleria.BitFlow/Receivers/**`), 22 results

Read [](file:///d%3A/Desk/Workspace/CS/Libs/Xpleria.BitFlow/src/Xpleria.BitFlow/Providers/FileDataProvider%605.cs#150-150), lines 150 to 230

Searched for regex `Task\.WhenAll|foreach \(var receiver|StateProvider\.ExecuteThreadSafeAsync` (``**/src/Xpleria.BitFlow/Providers/{GenericMemoryDataProvider`5,MemoryDataProvider`5,MemoryReadOnlyDataProvider`5,DataProvider`4,ReadOnlyDataProvider`4}.cs``), 27 results

Searched for regex `HasQueryFilter|IsDeleted|OnModelCreating` (`**/src/Xpleria.BitFlow.EFCore/Extensions/**`), no results

Searched for regex `await |AsAsyncEnumerable|SingleOrDefaultAsync|HasQueryFilter|IsDeleted` (``**/src/Xpleria.BitFlow.EFCore/EntityTable`3.cs``), 9 results

Searched for regex `Version|PackageId` (`**/src/**/*.csproj`), 20 results

Read [](file:///d%3A/Desk/Workspace/CS/Libs/Xpleria.BitFlow/src/Xpleria.BitFlow.EFCore/Extensions/ModelBuilderExtension.cs#1-1), lines 1 to 60

Searched for regex `Async` (`**/src/Xpleria.BitFlow.EFCore.Abstractions/Providers/**`), 8 results

Read [](file:///d%3A/Desk/Workspace/CS/Libs/Xpleria.BitFlow/src/Xpleria.BitFlow.EFCore.Sqlite/SqliteSelector.cs)

I have a complete picture. Here's the assessment.

## Migration status: Phases A–E substantially complete; H and G are largely outstanding

Verified: `dotnet build` succeeds (0 warnings, 0 errors), `dotnet test` passes 13/13 on net8.0 and net10.0.

| Phase | Scope | Status |
|---|---|---|
| **A** | `BitFlow.Abstractions` interfaces | ✅ **Complete** |
| **B** | `BitFlow.EFCore.Abstractions` interfaces | ✅ **Complete** |
| **C** | `BitFlow` in-memory layer | ✅ **Complete** |
| **D** | `BitFlow.EFCore` | ⚠️ **Mostly done** — 3 gaps |
| **E** | DB provider projects | ✅ **Complete** (nothing to do) |
| **F** | SignalR hub layer | ❓ **Not in workspace** — can't verify |
| **G** | TypeScript client | ❌ **Not started** |
| **H** | Tests/analyzers/guardrails | ⚠️ **Partial** — ~40% |

---

## Completed (evidence)

**Phase A** — All interfaces are `Async`-suffixed with trailing `CancellationToken = default`:
- `IDataProvider`2` → `DeleteAsync`/`GetOneAsync`/`UpdateAsync`
- `IReadOnlyDataProvider`2` → `GetAllAsync`/`WhereAsync` return `IAsyncEnumerable<TDataType>`
- `IDataReceiver`1`/`IReadOnlyDataReceiver`1` → `DeletedAsync`/`UpdatedAsync`/`AddedAsync`/`AddedRangeAsync`/`InitialListAsync`
- `IStateProvider` → `ExecuteThreadSafeAsync(Func<Task>, ct)` and generic `ExecuteThreadSafeAsync<TReturn>`

**Phase C** — `StateProvider.cs:19` uses `SemaphoreSlim gate` and implements `IDisposable` (`:23`). `DataStore`2.cs:16` derives from `ConcurrentDictionary<TKey, TValue>` and stays sync, exactly as the playbook recommended. `AddQueueProcessor`4.cs:38` uses `Channel.CreateUnbounded<TDataType>()` with `WaitToReadAsync`/`TryRead` batching and implements `IAsyncDisposable`. `EmptyDataReceiver`1`/`EmptyReadOnlyDataReceiver`1` return `Task.CompletedTask`. Receiver loops stay sequential with explicit comments — `MemoryDataProvider`5.cs:101`: *"notification order being preserved. Do not switch to Task.WhenAll."*

**Phase D (most)** — `EntityTable`3.cs` is fully converted: `AddAsync`, `AddRangeAsync`, `DeleteAsync`, `GetAllAsync` (`IAsyncEnumerable` via `AsAsyncEnumerable().WithCancellation(ct)`, `:118`), `GetOneAsync` (`SingleOrDefaultAsync`, `:133`), `SaveChangesAsync` (`:149`), `UpdateAsync` (`:177`). The 6+ `GetMultiple` overload family is collapsed into one `GetAllAsync(QueryOptions<TEntity>?, ct)` backed by the new `QueryOptions`1.cs` record in `EFCore.Config`. `DbProvider`6.cs` is fully async including `*InternalAsync` helpers.

**Phase E** — `SqliteSelector.cs:20` (and the MySql/PostgreSQL/SqlServer equivalents) are pure `DbContextOptionsBuilder` lambdas. Correctly left sync, as the playbook predicted.

**Blocking-call grep** — Clean. Zero hits for `.Result`, `.Wait()`, `GetAwaiter().GetResult()`, `async void`, `lock (`, or `Thread.Sleep` in src. The single `Task.Run` hit is `AddQueueProcessor`4.cs:51` (`Task.Run(this.QueueProcessorAsync)`), which is legitimate fire-and-forget long-running-consumer startup, not a sync bridge.

---

## Remaining work

### Phase D — 3 gaps

1. **Hooks are still sync** (`EntityTable`3.cs:205-228`). `AddHook`, `AddRangeHook`, `DeleteHook`, `GetHook`, `UpdateHook` are all `protected virtual bool`/`TEntity`. The playbook explicitly **recommended** converting these to `Task<bool> AddHookAsync(...)` *in this same pass* to avoid a second breaking change. This was not done.

2. **No EF Core global query filter for soft delete.** Zero `HasQueryFilter` hits repo-wide. ModelBuilderExtension.cs only does `SetDateTimeKind` and `SetEnumStringConverter`. Consequently `DeleteAsync` still manually sets `entity.IsDeleted = true` (`:92`) and `excludeRelatedEntities` is still threaded through every method signature — the exact manual filtering the playbook wanted replaced.

3. **Residual sync-shaped API**: `IReadOnlyDataProvider`2.cs:43` still declares `Task<IEnumerable<TDataType>> ExecuteQueryAsync(Action<IEnumerable<TDataType>> query, ct)`. `DbProvider`6.cs:66` implements it the same way — buffering into `IEnumerable` instead of streaming. Note `IDbProvider`3.cs:30,39` has already been upgraded to `IAsyncEnumerable<TDataType> ExecuteQueryAsync(...)`, so the base abstraction is inconsistent with the EF-specific one. Worth reconciling.

4. **File I/O is still sync** (`FileDataProvider`5.cs`): `Directory.CreateDirectory` (:178), `File.Move` (:180), `Directory.Exists` (:192), `Directory.Delete(recursive: true)` (:196), and `DeleteFileInternal` (:188) are all synchronous, with `DeleteFileInternal` called without a token from `UpdateFileAsync` (:161). The playbook §4.4 explicitly called for the async `System.IO` APIs. Low practical impact but it's an unclosed item.

### Phase H — mostly outstanding

1. **Analyzers not configured.** `CA2007`, `CA1849`, and `VSTHRD003`/`103`/`110` appear nowhere. common.props has `EnforceCodeStyleInBuild=true` and `TreatWarningsAsErrors=true` for Release, but no rule severities are set, and `Microsoft.VisualStudio.Threading.Analyzers` is not referenced. The compliance is currently by convention, not enforced.

2. **No "no blocking" regression test.** Nothing scans the tree for `.Result`/`.Wait()`/`Thread.Sleep`.

3. **Test coverage is thin for an async migration.** 13 tests total. Only 5 in ProviderAndStateTests.cs are `async Task`. There is **no SQLite integration test** for `EntityTable` CRUD (the playbook's explicit Phase D acceptance criterion) and **no Testcontainers** tests for Postgres/MySQL/SQL Server. `EntityTable`, `DbProvider`6`, and the soft-delete path have zero direct test coverage — which is precisely where the remaining gaps above live.

### Phase G — not started

data.service.ts still uses the string-keyed pattern (`:9`, `for (const hubMethod of [ 'Deleted', 'Updated' ])`), and `add`/`delete`/`update` (`:12`, `:28`, `:45`) take no `AbortSignal`.

### Rollout — not started

All four library projects still sit at `<Version>0.1.0</Version>` (`Xpleria.BitFLow.csproj:4`, `Xpleria.BitFLow.EFCore.csproj:4`, `Xpleria.BitFLow.EFCore.Abstractions.csproj:4`, plus the provider projects). There is **no CHANGELOG file** in the repo.

---

## Suggested order

1. Enable `CA2007`/`CA1849` as errors in common.props first — it will surface the remaining `ConfigureAwait` and sync-hook violations mechanically rather than by inspection.
2. Convert the five `EntityTable` hooks to `Task<...>Async` (closes gap 1 and the "ripple it all in one pass" recommendation).
3. Add the `HasQueryFilter(e => !e.IsDeleted)` global filter, then drop the now-redundant `excludeRelatedEntities` threading.
4. Reconcile `ExecuteQueryAsync` between the two abstractions.
5. Add the SQLite `EntityTable` integration test — it's the acceptance gate for Phase D and would have caught gaps 2 and 3.
6. Bump versions to `0.2.0` and write the changelog breaking-change entry.

One caveat on Phase F: there is no SignalR `Hub` subclass anywhere in this workspace, so I could not verify that the consumer layer compiles against the new async signatures. Per the playbook, that's your primary signal that Phases A–D are actually complete end-to-end.