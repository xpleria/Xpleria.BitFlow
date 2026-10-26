# AGENTS.md — Xpleria.BitFlow

Instructions for AI agents working in this repository.

## Before changing anything

1. Read the root `README.md` for the project shape (provider model, EF Core backends,
   TypeScript client) and `CHANGELOG.md` for the most recent breaking-change release
   (currently 0.2.0 — the async migration).
2. Read `agent-docs/README.md` for the current state of in-flight work. Two topics are
   **open** right now: Lamar decoupling and the overload-options refactor. Don't assume
   either is finished because a playbook document exists for it — playbooks describe a
   plan, not a completed state. Verify against source with the grep commands in each
   topic's own doc before relying on a status claim, including the ones in this file.
3. `agent-docs/lore/` holds finished or superseded planning documents, kept verbatim as
   historical record. Do not edit them to mark things done — if you close an item from
   one of them, record that in the relevant active topic folder or in a new progress note,
   and leave the lore file byte-identical.

## Conventions

- **Flat `agent-docs/`**, no deep numeric-prefix nesting (this is a phase-based library
  migration project, not an open-ended design/analysis project — see the sibling
  `Xpleria.LightFrame` repo for the same convention).
- One subfolder per active topic (`lamar-decoupling/`, `overload-options-refactor/`),
  named for the work, not for a date or a session.
- A topic folder's doc is both the plan and the running status — update it in place as
  items close, don't fork a second "progress" file unless the plan document gets large
  enough to need the split (see the `agent-docs-progress-notes` skill for when that split
  is worth it).
- When a topic's work is fully verified complete, move its folder's contents into
  `agent-docs/lore/` and update `agent-docs/README.md`'s status table — don't leave a
  "done" topic sitting next to the active ones.
- Do not promote anything from `agent-docs/` into a permanent `docs/` tier unless asked;
  this repo does not currently have one.

## Verifying "done" claims

Every status claim in `agent-docs/README.md` was produced by grepping the actual source,
not by reading the planning documents' own prose. Before trusting or updating that table,
re-run the equivalent check rather than carrying a stale claim forward:

```bash
# Lamar decoupling
grep -rln "Lamar\|IContainer" --include=*.cs src/ | grep -v '/obj/'

# Overload collapse
grep -rn "ExecuteQueryAsync\|WhereAsync" --include=*.cs \
  src/Xpleria.BitFlow.EFCore/Providers/DbProvider*.cs \
  src/Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider*.cs
grep -n "includeRelatedEntities" src/Xpleria.BitFlow.EFCore/EntityTable*.cs
```
