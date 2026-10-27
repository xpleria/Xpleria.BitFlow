# 03 — Dependency Injection

**Status: stub — not yet written.** See `docs/README.md`'s recommended-structure
table for how this folder's status should be kept current.

## Planned scope

- How the library resolves its own collaborators **today**: `Lamar.IContainer`,
  `container.GetInstance<T>()` / `container.GetAllInstances<T>()`.
- Which classes hold the container directly (the three "root points" — see
  `agent-docs/02-forge/01-lamar-decoupling/0010-lamar-decoupling-playbook.md` §0) versus which only
  pass it through to a base constructor.
- Explicitly **not** a design proposal — the target `IServiceProvider`-based design
  belongs to `agent-docs/02-forge/01-lamar-decoupling/`, which is in-flight, not-yet-done work.
  This folder documents the current (Lamar-coupled) state only; link to the agent-docs
  topic for what's planned instead of restating it here.

## Read order

Read after `01-architecture-overview` and `02-async-implementation` — DI resolution
sits inside the async call chains the previous topic traces.
