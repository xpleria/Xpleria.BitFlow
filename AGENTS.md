# AGENTS.md — Xpleria.BitFlow

Instructions for AI agents working in this repository.

## Before changing anything

1. Read the root `README.md` for the project shape (provider model, EF Core backends,
   TypeScript client) and `CHANGELOG.md` for the most recent breaking-change release
   (currently 0.2.0 — the async migration).
2. Read root `docs/README.md` for the fact-checked, current-state documentation tree,
   and `agent-docs/README.md` for in-flight work. The quality roadmap is open under
   `agent-docs/02-forge/`; the completed overload-options refactor is in
   `agent-docs/01-lore/04-overload-options-refactor/`. Playbooks describe plans,
   not necessarily completed state. Verify status against source with the grep
   commands in each topic's own doc before relying on a status claim, including
   the ones in this file.
3. `agent-docs/01-lore/` holds finished or superseded planning documents, organised as
   topic subfolders (history), kept verbatim as historical record. Do not edit a
   `lore` file's original body to mark things done — append a dated "Progress update"
   section instead (see `01-lore/02-async-migration/0020-async-migration-progress.md`
   for the pattern), so existing line-number citations into it from elsewhere stay
   valid.

## Shared files in `.ref/`

- `.ref/` is the private exchange area for the project owner and AI agents to share working files, results, and assets. It is **not** a documentation tree or a place for permanent project decisions.
- Only `.ref/README.md` is tracked. Everything else under `.ref/` is git-ignored; do not force-add handoff files or folder READMEs.
- Put each related handoff in its own descriptive folder and include a folder `README.md` (also ignored) explaining its contents, purpose, how long it is needed, and when it may be deleted. Avoid loose files at the `.ref/` root.
- Read a handoff README before using or deleting its files. Preserve owner-supplied source files unless the README's deletion condition is met or the owner directs otherwise. Do not put secrets or credentials there.

## Conventions

- **Three numbered top-level folders**, in reading order: `01-lore/` (history),
  `02-forge/` (active work), `03-horizon/` (future work, not yet staged). All three
  always use topic subfolders — never a flat file directly inside them.
- **All doc files are lowercase-hyphen-case with a topic slug**
  (`0010-lamar-decoupling-playbook.md`, not `PLAYBOOK.md` and not the bare
  `0010-playbook.md` — name the topic in the filename even if the folder already
  implies it), except `agent-docs/README.md` and `AGENTS.md` themselves.
- A `02-forge/`/`03-horizon/` topic subfolder is named for the work, not a date or a
  session. A `01-lore/` topic subfolder is named for the historical subject matter.
- `02-forge/` topic files, e.g. for a topic named `lamar-decoupling`:
  `0010-lamar-decoupling-playbook.md` (design, usually frozen once work starts),
  `0020-lamar-decoupling-plan.md` (staged checkboxes),
  `0030-lamar-decoupling-progress.md` (status table, verification commands, known
  risks). Update `plan`/`progress` in place as items
  close — don't fork a second file beyond this three-file set unless a plan document
  gets large enough to need a further split (see the `agent-docs-progress-notes`
  skill for when that's worth it).
- When a `02-forge/` topic is fully verified complete, **weave it into
  `01-lore/`**: fold its content into the matching existing topic subfolder there, or
  create a new numbered one if it's genuinely a new topic — never drop it in flat.
  Update `agent-docs/02-forge/00-index.md`, `agent-docs/README.md`'s status table,
  and `01-lore/00-index.md`'s topic table in the same change.
- `03-horizon/` topics have no plan/progress tracking — just a `00-index.md`
  describing the idea. A topic promotes to `02-forge/` (gaining the
  `playbook`/`plan`/`progress` set) once someone commits to actually staging it.
- Promoting something from `agent-docs/` into the permanent `docs/` tier requires it
  to be fully done and independently source-verified — `docs/` is facts-only, never a
  plan or a proposal. Don't promote on your own initiative without checking whether
  the user wants it structured that way first, unless already asked to.

## Verifying "done" claims

Every status claim in `agent-docs/README.md` was produced by grepping the actual source,
not by reading the planning documents' own prose. Before trusting or updating that table,
re-run the equivalent check rather than carrying a stale claim forward:

```bash
# Lamar decoupling (done — must stay at 0 hits)
grep -rln "Lamar\|IContainer" --include=*.cs src/ | grep -v '/obj/'

# Overload collapse
grep -rn "ExecuteQueryAsync\|WhereAsync" --include=*.cs \
  src/Xpleria.BitFlow.EFCore/Providers/DbProvider*.cs \
  src/Xpleria.BitFlow/Providers/MemoryReadOnlyDataProvider*.cs
grep -n "includeRelatedEntities" src/Xpleria.BitFlow.EFCore/EntityTable*.cs
```

## Build gate

A change is green only when **both** pass:

1. Windows: `dotnet build Xpleria.BitFlow.slnx -c Release` (warnings are errors in Release —
   a Debug build is not evidence) and `dotnet test Xpleria.BitFlow.slnx -c Release --no-build`,
   one result line per test target framework.
2. Linux: the `Build and Test` step of `bitbucket-pipelines.yml` in its own image. The
   filesystem there is case-sensitive, so a file-name casing mistake (`Directory.build.props`,
   `BitFLow.csproj`) only shows up here. Bitbucket runs it on every push when the workspace
   has build minutes; otherwise run the step's script in `mcr.microsoft.com/dotnet/sdk:10.0`
   with Docker against a copy of the tracked tree.

`sh tools/gate.sh` runs both (needs Docker running; ends with `GATE_EXIT=0` when green).
Details in `docs/07-build-and-versioning/`.
