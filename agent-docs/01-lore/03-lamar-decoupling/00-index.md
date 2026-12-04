# 03-lamar-decoupling

**Status: done.** `Lamar.IContainer` was replaced by `IServiceProvider` /
`IServiceScopeFactory` on `feature/lamar-decoupling` (`e704c31`) and merged to `master`
in PR #4 (`e8209af`, 2026-10-28). Moved here from `02-forge/01-lamar-decoupling/` on
2026-12-04. `grep -rln "Lamar\|IContainer" --include=*.cs src/ test/` → 0 hits.

The files below are the historical record of how the work was planned and verified.
Current-state DI documentation belongs in `docs/03-dependency-injection/`.

## Files (reading order)

1. `0010-lamar-decoupling-playbook.md` — the target design (former root `LAMAR_DECOUPLING_PLAYBOOK.md`):
   replace `Lamar.IContainer` with `IServiceProvider`/`IServiceScopeFactory`.
2. `0020-lamar-decoupling-plan.md` — the staged implementation plan with checkboxes, cited against
   the source line numbers of the time.
3. `0030-lamar-decoupling-progress.md` — the status table, verification commands, and known risks
   (the `AddQueueProcessor`4` captive-dependency fix, the `DbProvider` lifetime-scoping caveat), with
   a closing progress update.

Line numbers and file names inside these files are those of the time they were written
(e.g. `Xpleria.BitFLow.csproj`, since renamed `Xpleria.BitFlow.csproj`).
