# 01 — Architecture Overview

**Status: stub — not yet written.** See `docs/README.md`'s recommended-structure
table for how this folder's status should be kept current.

## Planned scope

- The solution/project graph: `src/Xpleria.BitFlow.Abstractions`,
  `Xpleria.BitFlow`, `Xpleria.BitFlow.EFCore(.Abstractions)`, the four DB-provider
  projects, `Xpleria.BitFlow.SourceGenerators`, `src/xpleria-bit-flow` (TS client),
  `test/Xpleria.BitFlow.UnitTests`.
- The provider-hierarchy module map (which class derives from which, across
  `Xpleria.BitFlow` and `Xpleria.BitFlow.EFCore`).
- The role of the Roslyn source generator: which classes are hand-written
  (highest-arity per family) and which are generated wrappers — see
  `agent-docs/02-forge/01-lamar-decoupling/0020-lamar-decoupling-plan.md`'s header for the verified finding this topic
  should absorb and supersede once written.

## Read order

Intended to be read first — every other topic in `docs/` assumes the module map this
folder will establish.
