# 03 — Dependency Injection

**Status: stub — not yet written.** See `docs/README.md`'s recommended-structure
table for how this folder's status should be kept current.

## Planned scope

- How the library resolves its own collaborators **today**: `IServiceProvider`
  (`GetRequiredService<T>()` / `GetServices<T>()`) and, in `AddQueueProcessor`,
  `IServiceScopeFactory` (one async scope per batch). Lamar was removed in PR #4.
- Which classes hold the service provider directly (the three former "root points" — see
  `agent-docs/01-lore/03-lamar-decoupling/0010-lamar-decoupling-playbook.md` §0) versus which only
  pass it through to a base constructor.
- Explicitly **not** a design history — how and why the move off Lamar was planned
  lives in `agent-docs/01-lore/03-lamar-decoupling/`; this folder documents the
  current `IServiceProvider`-based state only.

## Read order

Read after `01-architecture-overview` and `02-async-implementation` — DI resolution
sits inside the async call chains the previous topic traces.
