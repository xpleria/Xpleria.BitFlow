# Receiver and state notifications outside the lock

## Idea

The memory provider has TODOs to move receiver notification to a separate task. Phase 4 notes that moving it outside the state-provider lock changes the ordering receivers currently observe.

## Why not staged / staging condition

Not staged: the ordering guarantee is an owner decision. Stage after the owner decides the required ordering and commits to work.

## Sources

``src/Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider`5.cs``; `agent-docs/02-forge/03-quality-roadmap/0030-quality-roadmap-progress.md` (Phase 4).
