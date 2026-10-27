# 02-async-migration

**Status: done.** The async-top-to-bottom conversion shipped as `CHANGELOG.md`
`[0.2.0]`. Both files below are historical records kept for how/why the work was
planned and verified — current-state documentation of the resulting async
implementation lives in `docs/02-async-implementation/`, not here.

## Files (reading order)

1. `0010-async-migration-playbook.md` — the original design playbook (former root
   `ASYNC_MIGRATION_PLAYBOOK.md`). Kept verbatim below its status banner.
2. `0020-async-migration-progress.md` — the audit that verified the playbook against source (former
   root `ASYNC_MIGRATION_PENDING_WORK.md`), with a **Progress update** section
   appended 2026-10-27 closing out every gap the original audit found (one by design,
   one tracked in `02-forge/02-overload-options-refactor/`).

## Cross-references

- `docs/02-async-implementation/` — the current-state, fact-checked documentation of
  the async implementation these files describe the *history* of. If you're asking
  "what does the async code do today", read that folder, not this one.
- `agent-docs/02-forge/02-overload-options-refactor/` — the one item this migration's
  audit found still open (`ExecuteQueryAsync`/`WhereAsync` reconciliation), now tracked
  as its own active topic.
