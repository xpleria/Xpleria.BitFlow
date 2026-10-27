# 01-lamar-decoupling

**Status: not done.** `grep -rln "Lamar\|IContainer" --include=*.cs src/ | grep -v
/obj/` still hits 11 production files as of the last verification recorded in
`0030-lamar-decoupling-progress.md`.

## Files (reading order)

1. `0010-lamar-decoupling-playbook.md` — the target design (former root `LAMAR_DECOUPLING_PLAYBOOK.md`):
   replace `Lamar.IContainer` with `IServiceProvider`/`IServiceScopeFactory`.
2. `0020-lamar-decoupling-plan.md` — the staged implementation plan with checkboxes, cited against live
   source line numbers.
3. `0030-lamar-decoupling-progress.md` — the status table, verification commands, and known risks a
   reviewer must not take on trust (the `AddQueueProcessor`4` captive-dependency risk,
   the `DbProvider` lifetime-scoping caveat).

When this topic is fully verified done, move it into `agent-docs/01-lore/` as a new
numbered subfolder (woven in, not dropped flat) and update `agent-docs/02-forge/00-index.md`
and `agent-docs/README.md`.
