# 07 — Build and Versioning

**Status: stub — not yet written.** See `docs/README.md`'s recommended-structure
table for how this folder's status should be kept current.

## Planned scope

- Multi-targeting: which TFMs (`net6.0`–`net10.0`) each project actually targets,
  and the version-pinning chain through `build/common.props` →
  `build/common.prod.props` / `build/common.test.props`.
- Analyzer/warnings-as-errors configuration (`CA2007`, `CA1849`, `VSTHRD003`,
  `VSTHRD103`, `VSTHRD110`) — confirm current enforcement scope (library projects vs
  test/consumer projects) against the live `.props` files; `docs/02-async-implementation/0040-best-practices-and-findings.md`
  has an initial verified reading of this that this topic should absorb and extend.
- Package versioning and the `CHANGELOG.md` process — including the currently
  **unresolved** `CHANGELOG.md` says `0.2.0` / `build/common.prod.props` says
  `0.1.0` inconsistency flagged in `agent-docs/02-forge/02-overload-options-refactor/0020-overload-options-refactor-plan.md` §6,
  which this topic should document as a known current-state fact, not silently
  reconcile.

## Read order

Read after `02-async-implementation` (the analyzer rules it documents originate in
this project's build config) and before `08-testing`.
