# 08 — Testing

**Status: written (2026-12-11)**, from `test/` at the merge of `test/provider-smoke`.
Each file's row is read from its test method names, not inferred from the file name.

## Projects

| Project | Runs | Needs |
| --- | --- | --- |
| `test/Xpleria.BitFlow.UnitTests` | 147 tests on `net8.0` and `net10.0` | nothing; EF Core tests use SQLite in-memory connections or the EF Core InMemory provider |
| `test/Xpleria.BitFlow.IntegrationTests` | 18 tests (6 scenarios × 3 engines) on `net8.0` and `net10.0` | Docker; otherwise every test is **skipped**, not failed |

Both are in `Xpleria.BitFlow.slnx`, so `dotnet test Xpleria.BitFlow.slnx -c Release` and
`tools/gate.sh` run both. Shared test build settings: `build/common.test.props`,
`test/Directory.Build.props`. Stack: xUnit 2.9.3, Shouldly, Moq, coverlet
(`Directory.Packages.props`).

## Unit tests — what each file covers

| File | Covers |
| --- | --- |
| `AsyncMigrationRegressionTests.cs` | Nested `ExecuteThreadSafe` on the state provider does not deadlock; `AddQueueProcessor` flush/dispose/cancellation are bounded; `ExecuteQueryAsync` filtering. |
| `ProviderAndStateTests.cs` | State provider execution and initialisation; empty receivers; memory provider add/filter/update/delete notifying state and receivers. |
| `OrderedReceiverDeliveryTests.cs` | Ordered background delivery: write order under concurrent writers, slow and throwing receivers, call-back without deadlock or gate inheritance, flush and disposal. |
| `MemoryReadOnlyDataProviderTests.cs` | `ExecuteQueryAsync` options, materialisation inside the state gate, cancellation. |
| `GenericMemoryDataProviderTests.cs` | Add / get / update / delete over the generic memory store, notifications, cancellation. |
| `FileDataProviderTests.cs` | File-backed provider: folders per model, key parsing (incl. `string` keys), delete. |
| `DbProviderBehaviourTests.cs` | `DbProvider` over SQLite: mapping, both `ExecuteQueryAsync` levels, CRUD, config flags. |
| `EntityTableBehaviourTests.cs` | `EntityTable` query composition (`QueryOptions` order, generated SQL, paging, tracking), hooks. |
| `EntityTableCorrectnessTests.cs` | Regressions for quality-roadmap Phase 1: count after filter, detached update, rethrown `DbUpdateException`, opt-in soft delete. |
| `SqliteEntityTableTests.cs` | `EntityTable` CRUD round trip and cancellation on SQLite. |
| `EntityBaseClassTests.cs` | `Entity` / `Entity<TKey>`: id assignment, `IsDeleted` default, `LastUpdated` stored as UTC. |
| `BaseModelTests.cs` | `BaseModel` UTC timestamp; `DataModel` / `FileDataModel` identity and file metadata. |
| `ModelBuilderExtensionTests.cs`, `ModelBuilderExtensionBehaviourTests.cs` | `SetDateTimeKind`, `SetEnumStringConverter`, `ApplySoftDeleteQueryFilter` (incl. null model builder). |
| `ServiceCollectionServiceExtensionsTests.cs` | `AddDbContext` overloads: config/selector resolution, scoped lifetime, missing config/selector errors. |
| `DataStoreAndConfigurationTests.cs` | `DataStore` dictionary behaviour; `DatabaseConfig` / `TableConfig` values. |
| `ArityGeneratorCoverageTests.cs` | `[GenerateGenericArity]` parameter order and the generated lower-arity provider wrappers. |
| `TestSupport.cs` | Shared doubles: test models, data store, state providers, receivers, memory providers. |

Tests build their own `IServiceProvider` with `ServiceCollection` + `BuildServiceProvider()`;
Lamar is not used (see `agent-docs/01-lore/03-lamar-decoupling/`).

## Integration tests

`ProviderSmokeTests.cs`: one abstract scenario class, run by `PostgreSqlSmokeTests`,
`MySqlSmokeTests` and `SqlServerSmokeTests`. Each engine gets one container per test class
(Testcontainers 4.17.0; images `postgres:17-alpine`, `mysql:8.4`,
`mcr.microsoft.com/mssql/server:2022-latest`), and the `DbContext` is configured **through
the package's own `IDbSelector`**. Scenarios: add + get round trip; predicate + order +
skip + count page (SQL translation on that engine); detached update persists; hard delete;
soft delete hidden by the query filter; `LastUpdated` filter in UTC.

`[DockerFact]` runs `docker info` once (30 s timeout, cached) and skips every test with a
reason when it fails, unless `BITFLOW_REQUIRE_DOCKER=1` is set — then the tests run and fail
instead. `tools/gate.sh` sets it for the host run whenever `docker info` succeeds there. The GitHub Actions Linux job has Docker and sets `BITFLOW_REQUIRE_DOCKER=1`, so they run
there on every push. `tools/ci-local.sh` and the Windows CI job have no Linux Docker daemon and
skip them. Locally they run wherever Docker is available:

```sh
dotnet test test/Xpleria.BitFlow.IntegrationTests -c Release
```

## Coverage

coverlet.msbuild is referenced by the unit test project. Measured 2026-12-11 on `net10.0`:

```sh
dotnet test test/Xpleria.BitFlow.UnitTests -c Release -f net10.0 -p:CollectCoverage=true \
  "-p:Include=[Xpleria.BitFlow]*%2c[Xpleria.BitFlow.EFCore]*"
```

| Assembly | Line | Branch | Method |
| --- | --- | --- | --- |
| `Xpleria.BitFlow` | 91.68 % | 87.67 % | 83.96 % |
| `Xpleria.BitFlow.EFCore` | 97.24 % | 92.1 % | 93.33 % |

The provider packages (`EFCore.PostgreSQL` / `MySql` / `SqlServer`) are one selector class
each; the integration tests exercise them and are not part of this measurement.

## Read order

Read last — it assumes familiarity with the provider model, EF Core layer, and DI
pattern documented in the earlier topics.
