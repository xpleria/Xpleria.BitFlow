# Xpleria.BitFlow — Documentation

This `docs/` tree is a **facts-based** documentation of the project's current state,
derived from the actual source code on this branch — not a design or proposal set.
Every claim in a written page cites the file (and usually the line) it is verified
against. If a page describes something that doesn't exist yet, it belongs in
`agent-docs/` (planning/in-flight work), not here.

For in-flight planning, open design questions, and the currently-active topics
(quality roadmap), see `agent-docs/README.md` —
that folder is the working surface; this one is the settled record of what the code
actually does today.

## Conventions

- **Folders:** `xx-folder-topic-slug` (two-digit prefix, reading order).
- **Files:** `xxxx-topic-slug.md` (four-digit prefix, reading order within the folder).
- **Numbering is the suggested reading order**, not a severity or priority ranking.
  Numbers are spaced (10, 20, 30...) to leave room for insertion without renumbering.
- **Every folder has a `00-index.md`** — what the folder covers, the read order for
  its files, and (for an unwritten topic) its planned scope so a reader can tell a
  gap from an oversight.
- Markdown throughout. Sequence/flow diagrams use PlantUML fenced code blocks
  (` ```plantuml `) rather than images, so they stay diffable and renderable by any
  PlantUML-aware viewer.
- **Facts only.** A page states what the code does, with a citation. A recommendation,
  an unimplemented target, or an open question belongs in `agent-docs/`, cross-linked
  from here if relevant — never asserted here as current state.

## Recommended structure

This is the **analysis** of how this project's documentation should be organised,
done once as a planning step. Topics are ordered for progressive disclosure: each
assumes only what an earlier topic already covered. **This table is the authority on
what should eventually exist — update the Status column as each folder is actually
written, in the same commit that writes it. A topic marked "Stub" has only a
`00-index.md` naming its planned scope; treat its content as not yet documented.**

| # | Folder | Covers | Status |
| - | --- | --- | --- |
| 01 | `01-architecture-overview` | Solution/project graph, the provider-hierarchy module map, the role of the Roslyn source generator (`Xpleria.BitFlow.SourceGenerators`) in producing lower-arity wrapper classes. The entry point for anyone new to the codebase. | Written (2026-12-11) |
| 02 | `02-async-implementation` | The async-top-to-bottom execution model: naming/signature conventions, the traced call chain from a public provider method through `StateProvider`'s locking to receiver notification, the EF Core / `EntityTable` / `AddQueueProcessor` async flows, and a best-practices audit (CancellationToken propagation, `ConfigureAwait`, disposal, analyzer enforcement). | Written |
| 03 | `03-dependency-injection` | How the library resolves its own collaborators **today** — `IServiceProvider` (`GetRequiredService`/`GetServices`) and `IServiceScopeFactory`, which classes hold the provider and which only pass it through. Cross-links `agent-docs/01-lore/03-lamar-decoupling/` for the history of the move off Lamar. | Written (2026-12-11) |
| 04 | `04-data-provider-model` | The core abstractions (`IBaseModel`, `IDataModel<TKey>`, `IDataProvider`, `IReadOnlyDataProvider`), the provider/table API surface, `QueryOptions<TEntity>`, and the soft-delete query filter. Data-model vs entity queries (`DataQueryOptions` / `QueryOptions` composition order, which member reads which option). | Current |
| 05 | `05-ef-core-providers` | The four database-backend provider projects (SQLite, MySQL, PostgreSQL, SQL Server) — what each `IDbSelector` implementation actually configures, and why they stay synchronous (`DbContextOptionsBuilder` composition, no I/O), how `AddDbContext` wires them. | Written (2026-12-11) |
| 06 | `06-typescript-client` | The checked-in TypeScript sources, imports, service/store behavior, and current real-time integration gaps. | Written (2026-12-11) |
| 07 | `07-build-and-versioning` | LTS-only multi-targeting (`net6.0`/`net8.0`/`net10.0`), Central Package Management and security pins, the `build/common*.props` chain, analyzer/warnings-as-errors configuration, package versioning, CI. | Written (2026-12-04) |
| 08 | `08-testing` | The unit test project's actual structure and coverage — what `AsyncMigrationRegressionTests.cs`, `ProviderAndStateTests.cs`, `SqliteEntityTableTests.cs`, etc. each assert; the Docker integration tests; measured coverage. | Written (2026-12-11) |

Re-derive this table's topic list, not just its Status column, if the project's shape
changes enough that a topic should split, merge, or a new one is needed — don't let a
structural change go undocumented here while the Status column still looks current.
