# 06 — TypeScript Client

This page describes the checked-in source under `src/xpleria-bit-flow/`, not a verified working package. The client and real-time sync direction is an open owner decision in the [quality roadmap](../../agent-docs/02-forge/03-quality-roadmap/0010-quality-roadmap-playbook.md) (Phase 5).

## Source inventory

- `src/base-model.ts`, `src/data-model.ts`: `BaseModel.lastUpdated: string` and `DataModel.id: string`, with the latter extending the former.
- `src/services/base-data.service.ts`, `read-only-data.service.ts`, `data.service.ts`: the base, read-only and mutable service classes.
- `src/stores/read-only-data.store.ts`, `data.store.ts`: map-backed stores and event operations.

Paths above are relative to `src/xpleria-bit-flow/`. The directory contains no `package.json` or `tsconfig.json`. Local imports between the listed model, service and store files resolve; `./hub.service` from `base-data.service.ts` and `../event-emitter` from both stores have no matching source file in this tree. The stores import `rxjs`, but this directory has no package manifest declaring it. No SignalR hub implementation exists in the .NET `src/` projects.

## Dispatch expressed by the sources

`base-data.service.ts` passes `Added` and `InitialList` to its missing `HubService` base and sends `GetAll` or `GetMultiple`; `data.service.ts` registers `Deleted` and `Updated`, sends `Add`, `Delete`, and `Update`, and applies received updates to its store. Its `add`, `delete`, and `update` signatures do not accept `AbortSignal`. `read-only-data.service.ts` removes an item locally. These calls describe the checked-in code, not an established working end-to-end hub contract.
