# 05 — EF Core Providers

**Status: written (2026-12-11)**, from `src/` at `ad8215e`.

## The four packages

Each package holds one class implementing `IDbSelector`
(`src/Xpleria.BitFlow.EFCore/IDbSelector.cs`):

```csharp
public interface IDbSelector
{
    Action<DbContextOptionsBuilder, IDatabaseConfig> SelectDatabase { get; }
}
```

| Package | Class | `SelectDatabase` calls | EF Core provider package | Targets |
| --- | --- | --- | --- | --- |
| `Xpleria.BitFlow.EFCore.Sqlite` | `SqliteSelector` | `UseSqlite(connectionString)` | `Microsoft.EntityFrameworkCore.Sqlite` (+ `SQLitePCLRaw.bundle_e_sqlite3` security pin) | `net6.0;net8.0;net10.0` |
| `Xpleria.BitFlow.EFCore.MySql` | `MySqlSelector` | `UseMySQL(connectionString)` | `MySql.EntityFrameworkCore` (Oracle) | `net8.0;net10.0` |
| `Xpleria.BitFlow.EFCore.PostgreSQL` | `PostgreSqlSelector` | `UseNpgsql(connectionString)` | `Npgsql.EntityFrameworkCore.PostgreSQL` | `net8.0;net10.0` |
| `Xpleria.BitFlow.EFCore.SqlServer` | `SqlServerSelector` | `UseSqlServer(connectionString)` | `Microsoft.EntityFrameworkCore.SqlServer` | `net8.0;net10.0` |

Each `SelectDatabase` passes only `IDatabaseConfig.ConnectionString`
(`src/Xpleria.BitFlow.EFCore.Abstractions/Config/IDatabaseConfig.cs`); no provider-specific
options (retry policy, server version, timeouts) are set. `DatabaseConfig`
(`src/Xpleria.BitFlow.EFCore/Config/DatabaseConfig.cs`) is the plain implementation.
Package versions per target are in `Directory.Packages.props`; the MySQL project also
silences `MSB3246` (`NoWarn` in its csproj).

## Why they are synchronous

`SelectDatabase` only adds a provider extension to a `DbContextOptionsBuilder`; no
connection is opened at that point. EF Core opens connections later, inside the async
calls of `EntityTable` / `DbProvider`. So there is nothing to await, and the delegate
stays an `Action` (this confirms the claim in
`agent-docs/01-lore/02-async-migration/0010-async-migration-playbook.md` §6 against source).

## How a context gets its provider

`AddDbContext<TDbContext, TDbConfig, TDbSelector>`
(`src/Xpleria.BitFlow.EFCore/Extensions/ServiceCollectionServiceExtensions.cs`) registers a
**scoped** factory. Per scope it creates a `DbContextOptionsBuilder<TDbContext>`, resolves
`TDbConfig` and `TDbSelector` from the container (throwing `InvalidOperationException` that
names the missing type), calls `SelectDatabase`, then the caller's
`createDbContextInstance`. The two shorter overloads default `TDbConfig` to
`IDatabaseConfig` and `TDbSelector` to `IDbSelector`. The extension registers neither the
config nor the selector — the application does, for example:

```csharp
services.AddSingleton<IDatabaseConfig>(new DatabaseConfig(connectionString));
services.AddSingleton<IDbSelector, PostgreSqlSelector>();
services.AddDbContext<AppDbContext>(options => new AppDbContext((DbContextOptions<AppDbContext>)options.Options));
```

More on DI: `docs/03-dependency-injection/`.

## Tests

`SqliteSelector` itself is not referenced by any test; the unit tests call `UseSqlite`
directly on the same engine. The other three selectors run in
`test/Xpleria.BitFlow.IntegrationTests` against real containers (`docs/08-testing/`).

## Read order

Read after `04-data-provider-model` — these providers are concrete backends for the
abstractions that topic documents.
