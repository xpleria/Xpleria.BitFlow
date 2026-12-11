# 02-overload-options-refactor

**Status: partially done.** The `GetAll`/`GetMultiple` collapse is done. Three overload
families are still open: `ExecuteQueryAsync`/`WhereAsync` on `DbProvider`6`/
`MemoryReadOnlyDataProvider`5`, and the bare `includeRelatedEntities` bool threaded
through `EntityTable`3`.

## Files (reading order)

1. `0010-overload-options-refactor-playbook.md` — the source design (former root `OVERLOAD_OPTIONS_REFACTOR.md`),
   unmodified by the plan below.
2. `0020-overload-options-refactor-plan.md` — the staged collapse plan, including the behaviour-change caveats
   (`Predicate`/`Take` ordering, `AsNoTracking` default) that are **not** pure
   refactors — record any such decision in `0030-overload-options-refactor-progress.md` before writing code.
3. `0030-overload-options-refactor-progress.md` — the status table and the still-open `build/common.prod.props`
   `0.1.0` vs. `CHANGELOG.md` `0.2.0` version-string discrepancy this topic tracks.

When this topic is fully verified done, move it into `agent-docs/01-lore/` as a new
numbered subfolder (woven in, not dropped flat) and update `agent-docs/02-forge/00-index.md`
and `agent-docs/README.md`.
