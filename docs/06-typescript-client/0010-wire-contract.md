# Real-time sync — wire contract (v1)

**Status:** settled 2026-12-11. Owner decisions "2. B. Ordered background delivery" and
"3. A. Build it". Both sides implement it and the end-to-end suite passes: the npm client's
`tests-e2e/` (repo `xpleria/xpleria-bit-flow`) against `test/Xpleria.BitFlow.E2EServer` here,
over WebSockets.

Two implementations follow this file and nothing else:

- .NET: `src/Xpleria.BitFlow.SignalR` (NuGet `Xpleria.BitFlow.SignalR`) in this repo.
- TypeScript: npm `@xpleria/bit-flow`, repo `github.com/xpleria/xpleria-bit-flow`
  (local `D:/Desk/Workspace/TS/Libs/xpleria-bit-flow`).

## Transport

ASP.NET Core SignalR, JSON hub protocol (default), camelCase property names (SignalR's
default `System.Text.Json` settings). One hub **per data type**, mapped at a URL the app
chooses (for example `/hubs/notes`). Dates (`lastUpdated`) travel as ISO-8601 strings.

## Client → server (hub methods, invoked with `connection.invoke`)

| Method | Arguments | Returns | Server behaviour |
| --- | --- | --- | --- |
| `GetAll` | — | `T[]` | `IReadOnlyDataProvider.GetAllAsync` |
| `GetMultiple` | `lastUpdated: string \| null`, `count: number` | `T[]` | Items with `LastUpdated > lastUpdated` (all when `null`), ordered by `LastUpdated` ascending, first `count` (`count <= 0` = no limit) |
| `Add` | `item: T` | `TKey` | `AddAsync` |
| `AddRange` | `items: T[]` | `number` | `AddRangeAsync` |
| `Update` | `item: T` | `boolean` | `IDataProvider.UpdateAsync`; read-only hub: hub error |
| `Delete` | `id: TKey` | `boolean` | `IDataProvider.DeleteAsync`; read-only hub: hub error |

SignalR has no overloads: `GetMultiple` is the single two-argument form above (the old TS
code's one-argument call is replaced). Server exceptions reach the client as a rejected
promise (SignalR `HubException` text only; details are logged server-side).

## Server → client (events, `connection.on`)

| Event | Payload | When |
| --- | --- | --- |
| `InitialList` | `T[]` | To the caller only, right after it connects (`OnConnectedAsync`): the full list (`GetAllAsync`). Also sent again after each reconnect, because reconnecting is a new connection. |
| `Added` | `T` | Broadcast to all connections of that hub after an add |
| `AddedRange` | `T[]` | Broadcast after an add-range |
| `Updated` | `T` | Broadcast after an update |
| `Deleted` | `T` | Broadcast after a delete (the deleted item, not only its key) |

Broadcasts come from `IDataReceiver<T>` callbacks, so they reflect every write through the
provider — by any client or by server code — in write order (ordered background delivery,
decision 2B). A client's own write is broadcast back to it too; the client applies events
idempotently (set by key).

## Client state rules

- The store is keyed by the client's `getId(item)`.
- `InitialList` replaces the store's contents (not merge).
- `Added`/`Updated` set by key; `Deleted` removes by key; `AddedRange` sets each.
- Events arriving before `InitialList` are for writes the list already contains; `InitialList`
  replaces the store, and every later event is applied on top. The server guarantees this: it
  takes the snapshot inside the provider's gate and sends `InitialList` from the ordered
  notification queue (`IOrderedSnapshotSource<T>.DeliverSnapshotInOrderAsync`), so no write
  falls between the snapshot and the first event after it.

## Out of scope for v1

Authentication/authorisation (apps add `[Authorize]` via the hub registration options or a
derived hub), per-user filtering/groups, offline queueing, conflict resolution, binary
(MessagePack) protocol, generated contracts (horizon 06).
