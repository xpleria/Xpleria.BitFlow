# 02 — Async Implementation

This folder is a **fact-checked** review of the async conversion of Xpleria.BitFlow
(the work described historically in `agent-docs/01-lore/02-async-migration/0010-async-migration-playbook.md` and
`agent-docs/01-lore/02-async-migration/0020-async-migration-progress.md`, and recorded as shipped in
`CHANGELOG.md` `[0.2.0]`). Every claim in these documents was verified against the
live source on branch `docs/agent-docs-consolidation` (based on
`feature/async-top-to-bottom`) by reading the cited file at the cited line — not by
trusting the lore docs or the changelog. Where the lore docs turned out to be stale,
that is called out explicitly rather than repeated as fact.

## Read order

1. **`0010-conventions-and-scope.md`** — the naming/signature conventions the codebase
   actually follows (`Async` suffix, trailing `CancellationToken = default`, `Task` vs
   `IAsyncEnumerable<T>` rules), with citations, and any file that deviates.
2. **`0020-provider-and-stateprovider-flow.md`** — a traced, cited call chain for a
   mutation (`AddAsync`) from the public provider API, through the `StateProvider`
   `SemaphoreSlim` gate, to receiver notification, for the in-memory provider stack.
3. **`0030-entitytable-dbprovider-and-addqueueprocessor-flow.md`** — the same kind of
   trace through `EntityTable`'s hooks/CRUD, `DbProvider`'s wrapping, and
   `AddQueueProcessor`'s `Channel`-based background consumer, including its
   construction-time dependency resolution and drain-on-dispose lifecycle.
4. **`0040-best-practices-and-findings.md`** — the audit verdict: a Pass/Gap table,
   direct answers to all three review questions, and test-coverage gaps.

## Verdict summary (expanded in file 4)

**Q1 — Anything still needing conversion to async?** No. Every I/O-adjacent method in
`src/` returns `Task`, `Task<T>`, `ValueTask`, or `IAsyncEnumerable<T>`. The one
intentional exception is `FileDataProvider`5.cs`'s direct calls to
`Directory.CreateDirectory`, `File.Move`, `Directory.Exists`, and `Directory.Delete`
(`FileDataProvider`5.cs:186-188,204,209,327-329`) — these have no BCL async
equivalents, so wrapping them in `Task.Run` would add a thread-pool hop without making
the syscall non-blocking. That rationale (documented in `CHANGELOG.md:61` and in-code
comments at `FileDataProvider`5.cs:182-183,202`) still holds verified against current
.NET BCL surface (no `DirectoryAsync`/`FileAsync` APIs exist as of .NET 10). A
repo-wide grep for `.Result`, `.Wait()`, `GetAwaiter().GetResult()`, and `async void`
across `src/` returned zero hits.

**Q2 — Is the async that exists implemented to best practice?** Yes, with a small,
explicitly-documented, justified exception. `CancellationToken` is threaded through
every public hop traced in files 2–3 (provider → `StateProvider` gate → receiver;
`EntityTable` → `DbProvider` → provider → `StateProvider` → receiver; `AddQueueProcessor`
construction → consumer loop → batch write). `ConfigureAwait(false)` is applied to
every `await` in library code (`src/Xpleria.BitFlow*`, excluding tests) with no
exceptions found. `IAsyncEnumerable<T>` producers correctly use
`[EnumeratorCancellation]` everywhere one is declared. `IDisposable`/`IAsyncDisposable`
are implemented correctly (`StateProvider.cs:16,25`; `AddQueueProcessor`4.cs:31,93-97,194-216`).
The one analyzer-suppressed deviation is a single `#pragma warning disable VSTHRD003`
block in `AddQueueProcessor`4.cs:246-268`, with an in-code justification that is
verified true (every `await` in the library uses `ConfigureAwait(false)`, so the
rule's deadlock scenario cannot occur there).

**Q3 — Traced call chains.** All five requested chains (in-memory provider stack,
`StateProvider` gate/reentrancy, `AddQueueProcessor`, EF Core layer, `FileDataProvider`,
receiver notification ordering) were traced hop-by-hop with code excerpts; see files
2 and 3. The `agent-docs/01-lore/02-async-migration/0020-async-migration-progress.md` lore doc's open items
(sync hooks, no soft-delete query filter, inconsistent `ExecuteQueryAsync` abstraction,
analyzers not configured, thin test coverage) were each independently re-verified against
current source: all are now closed, matching that doc's own "Status: superseded" banner.
One further discrepancy was found and has since been **fixed**: the analyzer rule set
configured in `build/common.props:19` (`CA2007;CA1849;VSTHRD003;VSTHRD103;VSTHRD110`) did
not match what `CHANGELOG.md:52` claimed at the time
(`CA2007, CA1849, VSTHRD2001, VSTHRD100, VSTHRD103, VSTHRD2002` — `VSTHRD2001`/`VSTHRD2002`
are not real analyzer rule IDs). `CHANGELOG.md` was corrected 2026-10-27 to list the real
IDs; see file 4 for the record.
