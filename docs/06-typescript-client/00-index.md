# 06 — TypeScript Client

**Status: stub — not yet written.** See `docs/README.md`'s recommended-structure
table for how this folder's status should be kept current.

## Planned scope

- The `src/xpleria-bit-flow` package layout: DTOs, `services/`, `stores/`.
- The current SignalR hub dispatch pattern: string-keyed `registerHubMethod('Added'
  | 'Deleted' | 'Updated')`-style calls (verify exact current shape against
  `data.service.ts` when written — a prior playbook described this as the state
  before any client-side work landed; re-check, don't copy).
- Current absence of `AbortSignal` support on `add`/`delete`/`update` calls, stated
  as a fact about today's client, not a complaint.

## Read order

Read after `04-data-provider-model` — the client DTOs mirror the C# models that
topic documents.
