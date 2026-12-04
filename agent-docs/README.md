# agent-docs

Working notes and plans for AI agents operating on Xpleria.BitFlow. This is the
**working surface** — in-flight design, plans, and progress tracking. Settled,
source-verified facts about the current codebase belong in root `docs/` instead
(cross-linked from here where relevant), not duplicated here.

## Layout

Three numbered top-level folders, in reading order:

| # | Folder | Purpose |
| - | --- | --- |
| 01 | `01-lore/` | Finished or superseded planning work, kept as history. RAG-optimized, topic-based, hierarchical, progressive-disclosure — same convention as root `docs/`: numbered topic subfolders, each with a `00-index.md` and numbered files. **Weave in, don't dump**: when a `02-forge/` topic finishes, fold it into the matching (or a new) numbered subfolder here rather than adding a flat file. |
| 02 | `02-forge/` | Current affairs — work actively in progress. Always topic subfolders (`xx-topic-slug/`), one per workstream, each holding a numbered `playbook`/`plan`/`progress` file set. |
| 03 | `03-horizon/` | Future work — not yet started, not yet staged into `02-forge/`. Always topic subfolders; a topic promotes to `02-forge/` once someone commits to planning it. |

All doc files are **lowercase-hyphen-case with a topic slug** (e.g.
`0010-lamar-decoupling-playbook.md`, not `PLAYBOOK.md` and not the bare
`0010-playbook.md` — the slug must name the topic even if it's also implied by the
folder), except this file and `AGENTS.md` themselves, which keep their conventional
uppercase names.

## Status as of 2026-12-04 (verified against source, not assumed from the docs)

| Topic | Location | State |
| --- | --- | --- |
| Original overhaul brainstorm | `01-lore/01-project-overhaul/0010-project-overhaul-overview.md` | ✅ Superseded — the 9-point list that spawned every other topic below. Read it for provenance, not status. |
| Async-top-to-bottom migration | `01-lore/02-async-migration/0010-async-migration-playbook.md` + `0020-async-migration-progress.md` | ✅ Done — shipped as CHANGELOG `[0.2.0]`. Hooks are `*Async`, `HasQueryFilter` soft-delete filter exists, analyzers (`CA2007`/`CA1849`/`VSTHRD003`/`103`/`110`) enabled in `build/common.props` **and now correctly described in `CHANGELOG.md`** (fixed 2026-10-27 — it previously named non-existent `VSTHRD2001`/`VSTHRD2002` rule IDs), SQLite integration test exists. Full current-state documentation lives in `docs/02-async-implementation/`. |
| Lamar → `IServiceProvider` decoupling | `01-lore/03-lamar-decoupling/` | ✅ Done — merged in PR #4 (`e8209af`). `grep -rln "Lamar\|IContainer" --include=*.cs src/ test/` → 0 hits (re-run 2026-12-04). |
| Overload-explosion → options objects | `02-forge/02-overload-options-refactor/` | ⚠️ **Partially done.** `GetAll`/`GetMultiple` collapse is done. `ExecuteQueryAsync`/`WhereAsync` (4+2 overloads) and the `includeRelatedEntities` bool threading are still present — scheduled as Phase 4 of the quality roadmap. |
| Quality roadmap (build/CI, correctness, LTS targets + CPM, coverage, query API) | `02-forge/03-quality-roadmap/` | 🚧 In progress — Phases 0–4 approved for autonomous execution 2026-12-04. |
| Future-work backlog | `03-horizon/` | Empty — no topics staged yet. |

Re-verify with the grep commands cited in each topic folder's own doc before trusting
this table on a later date; it is a snapshot, not a live view.
