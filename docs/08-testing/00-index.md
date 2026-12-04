# 08 — Testing

**Status: stub — not yet written.** See `docs/README.md`'s recommended-structure
table for how this folder's status should be kept current.

## Planned scope

- The actual structure of `test/Xpleria.BitFlow.UnitTests/`: what each test file
  covers, read from the file itself (not inferred from its name) —
  `AsyncMigrationRegressionTests.cs`, `ProviderAndStateTests.cs`,
  `SqliteEntityTableTests.cs`, `BaseModelTests.cs`, `DataStoreAndConfigurationTests.cs`,
  `ModelBuilderExtensionTests.cs`, `ArityGeneratorCoverageTests.cs`.
- Test coverage gaps, cross-linked rather than duplicated from
  `docs/02-async-implementation/0040-best-practices-and-findings.md`'s "test coverage
  gaps for async behavior" section once that exists.
- `TestSupport.cs`'s role (shared test doubles/fixtures) and how tests build their
  `IServiceProvider` (`ServiceCollection` + `BuildServiceProvider()`; Lamar was removed
  from tests by the Lamar decoupling — see `agent-docs/01-lore/03-lamar-decoupling/`).

## Read order

Read last — it assumes familiarity with the provider model, EF Core layer, and DI
pattern documented in the earlier topics.
