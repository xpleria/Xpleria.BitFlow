# 06 — TypeScript Client

This page describes the checked-in source under `src/xpleria-bit-flow/`, not a verified working package. The server-side wire contract is in [real-time sync](../../agent-docs/02-forge/04-realtime-sync/0010-wire-contract.md); end-to-end client integration remains in progress.

## Source inventory

- `src/base-model.ts`, `src/data-model.ts`: `BaseModel.lastUpdated: string` and `DataModel.id: string`, with the latter extending the former.
- `src/services/base-data.service.ts`, `read-only-data.service.ts`, `data.service.ts`: the base, read-only and mutable service classes.
- `src/stores/read-only-data.store.ts`, `data.store.ts`: map-backed stores and event operations.

Paths above are relative to `src/xpleria-bit-flow/`. The directory contains no `package.json` or `tsconfig.json`. Local imports between the listed model, service and store files resolve; `./hub.service` from `base-data.service.ts` and `../event-emitter` from both stores have no matching source file in this tree. The stores import `rxjs`, but this directory has no package manifest declaring it.

## Server side: Xpleria.BitFlow.SignalR

The .NET package exposes `ReadOnlyDataHub<TKey, T>` and `DataHub<TKey, T>`, plus
`HubBroadcastReceiver<THub, T>` for provider notifications. Derive a concrete hub and
register a provider with the receiver type, store and singleton state provider. For example:

```csharp
using Microsoft.Extensions.Logging;
using Xpleria.BitFlow.Providers;
using Xpleria.BitFlow.SignalR;
using Xpleria.BitFlow.StateProviders;
using Xpleria.BitFlow.Stores;

builder.Services.AddBitFlowHub<NoteHub, Note>();
builder.Services.AddSingleton<DataStore<int, Note>>();
builder.Services.AddSingleton<StateProvider<Note>>();
builder.Services.AddSingleton<MemoryDataProvider<int, Note, HubBroadcastReceiver<NoteHub, Note>, DataStore<int, Note>, StateProvider<Note>>>();
builder.Services.AddSingleton<IDataProvider<int, Note>>(sp => sp.GetRequiredService<MemoryDataProvider<int, Note, HubBroadcastReceiver<NoteHub, Note>, DataStore<int, Note>, StateProvider<Note>>>());
app.MapBitFlowHub<NoteHub>("/hubs/notes");

public sealed class NoteHub : DataHub<int, Note>
{
    public NoteHub(IDataProvider<int, Note> provider, ILogger<ReadOnlyDataHub<int, Note>> logger)
        : base(provider, logger) { }
}
```

`Note` must implement `IDataModel<int>`. Use the same singleton provider for server-side
writes; receiver callbacks are delivered in order by its singleton state provider. The helper
also registers the receiver as `IDataReceiver<T>` and `IReadOnlyDataReceiver<T>`, for
providers using either interface as their receiver type. The checked-in TypeScript sources
above are not yet a verified end-to-end client for this contract.

## Dispatch expressed by the sources

`base-data.service.ts` passes `Added` and `InitialList` to its missing `HubService` base and sends `GetAll` or `GetMultiple`; `data.service.ts` registers `Deleted` and `Updated`, sends `Add`, `Delete`, and `Update`, and applies received updates to its store. Its `add`, `delete`, and `update` signatures do not accept `AbortSignal`. `read-only-data.service.ts` removes an item locally. These calls describe the checked-in code, not an established working end-to-end hub contract.
