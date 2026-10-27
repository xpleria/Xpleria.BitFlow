# 02-forge

**Current affairs — work actively in progress.** Every topic here has a plan and a
running status; nothing in this folder is finished (a finished topic graduates to
`01-lore/`, woven into its topic hierarchy, not left here marked "done"). Always
organised as topic subfolders (`xx-topic-slug/`), one per active workstream, named for
the work itself rather than a date or session.

## Topics (reading order — no dependency between them; order reflects when each was opened)

| # | Folder | Covers | Status |
| - | --- | --- | --- |
| 01 | `01-lamar-decoupling/` | Removing the `Lamar.IContainer` dependency in favor of `Microsoft.Extensions.DependencyInjection` abstractions. | Not done — 11 production files still reference Lamar/`IContainer`. |
| 02 | `02-overload-options-refactor/` | Collapsing the remaining overload families (`ExecuteQueryAsync`/`WhereAsync`, the `includeRelatedEntities` bool) onto options records. | Partially done — see the topic's own plan/progress files. |

Each topic folder has its own `00-index.md`, a numbered `playbook` (design), `plan`
(staged checkboxes), and `progress` (status table) file. Re-verify a topic's status
against source with that topic's own "verification commands" section before trusting
the table above — it is a snapshot.
