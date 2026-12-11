# Receiver and state notifications outside the lock

**Done (2026-12-11).** Owner chose "B. Ordered background delivery"; implemented on branch
`feat/ordered-receiver-delivery`. Current behaviour: `docs/04-data-provider-model/00-index.md`,
"Receiver notifications". State-provider notifications stay inside the gate. The text below is the
original horizon note.

## Idea

The memory provider has TODOs to move receiver notification to a separate task. Phase 4 notes that moving it outside the state-provider lock changes the ordering receivers currently observe.

## Why not staged / staging condition

Not staged: the ordering guarantee is an owner decision. Stage after the owner decides the required ordering and commits to work.

## Sources

``src/Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider`5.cs``; `agent-docs/02-forge/03-quality-roadmap/0030-quality-roadmap-progress.md` (Phase 4).
