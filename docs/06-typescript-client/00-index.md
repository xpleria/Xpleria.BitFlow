# 06 — TypeScript Client

The TypeScript client is the npm package **`@xpleria/bit-flow`**, in its own repository
[`xpleria/xpleria-bit-flow`](https://github.com/xpleria/xpleria-bit-flow) (not yet published to npm;
the owner does the first publish). Client and server follow the
[wire contract](0010-wire-contract.md). The end-to-end suite in that repo (`npm run test:e2e`,
with `BITFLOW_E2E_SERVER_PROJECT` pointing at `test/Xpleria.BitFlow.E2EServer` here) runs two
clients against a real server over WebSockets: CRUD broadcasts, queries, server-side writes in
order, error propagation, and store replacement on reconnect.

`src/xpleria-bit-flow/` in this repo is the legacy, unbuildable source the package was ported
from. It is superseded and kept only until the owner decides to remove it.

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
