# 01-lore

**Historical record of finished or superseded planning work.** Nothing in this folder
describes outstanding work — read a topic's own status banner before trusting any
claim inside it as current. Finished-work topics from `02-forge/` graduate here when
fully verified complete; moving a topic in means **weaving it into the existing
topic hierarchy** below (merging into the matching subfolder, or adding a new numbered
subfolder if it's genuinely a new topic) — never dropping a new flat file at this
level. This folder follows the same RAG-optimized, topic-based, progressive-disclosure
convention as root `docs/`: numbered topic subfolders (`xx-topic-slug/`), each with its
own `00-index.md` and numbered files in reading order.

## Topics (reading order)

| # | Folder | Covers | Status |
| - | --- | --- | --- |
| 01 | `01-project-overhaul/` | The original 9-point overhaul brainstorm that spawned every other topic in this repo's doc tree (async migration, Lamar decoupling, overload-options refactor, and three points never picked up into a dedicated doc). | Superseded — read for provenance, not status. |
| 02 | `02-async-migration/` | The async-top-to-bottom migration: the original design playbook, and the audit that verified it against source (now closed out with a progress update). | Done — see the topic's own index. |
| 03 | `03-lamar-decoupling/` | Replacing `Lamar.IContainer` with `IServiceProvider`/`IServiceScopeFactory` (former `02-forge/01-lamar-decoupling/`). | Done — merged to `master` in PR #4 (`e8209af`). |
| 04 | `04-overload-options-refactor/` | Completed options-object query API refactor, formerly in forge. | Done — see the topic index. |
| 05 | `05-notification-delivery/` | Moving receiver notifications out of the gate (formerly horizon 01); owner chose ordered background delivery. | Done 2026-12-11. |

Read `01-project-overhaul/` first for context on *why* the other topics exist, then
`02-async-migration/` and `03-lamar-decoupling/` for the closed topics.
