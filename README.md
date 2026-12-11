# Xpleria.BitFlow

> A high-performance, modular data provider and state synchronization framework for .NET and TypeScript.

[![.NET](https://img.shields.io/badge/.NET-6.0%20%7C%207.0%20%7C%208.0%20%7C%209.0%20%7C%2010.0-512BD4)](https://dotnet.microsoft.com/)
[![C# Version](https://img.shields.io/badge/C%23-12.0-green.svg)](https://docs.microsoft.com/en-us/dotnet/csharp/)

---

## 🌟 Overview

**Xpleria.BitFlow** is an enterprise-grade data management, persistence, and state synchronization framework for .NET applications. It provides a unified data access abstraction over In-Memory caching, file-backed storage, and Entity Framework Core relational databases (SQLite, PostgreSQL, MySQL, SQL Server), paired with TypeScript client bindings for frontend synchronization.

---

## 🚀 Key Features

- **Unified Data Provider Model**: Consistent interfaces (`IDataProvider`, `IReadOnlyDataProvider`, `IFileDataProvider`) across in-memory, file-backed, and database-backed implementations.
- **EF Core Integration**: Native support for Entity Framework Core with provider packages for:
  - 📄 **SQLite** (`Xpleria.BitFlow.EFCore.Sqlite`)
  - 🐘 **PostgreSQL** (`Xpleria.BitFlow.EFCore.PostgreSQL`)
  - 🐬 **MySQL** (`Xpleria.BitFlow.EFCore.MySql`)
  - 🗄️ **SQL Server** (`Xpleria.BitFlow.EFCore.SqlServer`)
- **Real-Time State & Synchronization**: Background queue processing and state provider hooks for coordinated updates via `AddQueueProcessor`.
- **TypeScript Client Bindings**: Frontend DTOs, services, and state stores in `src/xpleria-bit-flow`.
- **Extensible & DI-Ready**: Clean abstractions built on `Microsoft.Extensions.DependencyInjection` (`IServiceProvider` / `IServiceScopeFactory`); works with any compatible container.
- **Multi-Targeting**: Explicitly targets the LTS releases — **.NET 6.0**, **.NET 8.0** and **.NET 10.0** (the database provider packages: .NET 8.0 and 10.0). Apps on .NET 7, 9 or 11 consume the nearest lower LTS build.

---

## 🏗️ Architecture & Project Structure

The solution is organized into modular assemblies:

```text
src/
├── Xpleria.BitFlow.Abstractions/       # Core interfaces (IBaseModel, IDataModel, IDataProvider, etc.)
├── Xpleria.BitFlow/                    # Core implementations, stores, providers, state providers, and receivers
├── Xpleria.BitFlow.EFCore.Abstractions/# EF Core contracts and configuration interfaces
├── Xpleria.BitFlow.EFCore/             # EntityTable, model builder helpers, and DbProvider abstractions
├── Xpleria.BitFlow.EFCore.Sqlite/      # SQLite provider implementation
├── Xpleria.BitFlow.EFCore.PostgreSQL/  # PostgreSQL provider implementation
├── Xpleria.BitFlow.EFCore.MySql/       # MySQL provider implementation
├── Xpleria.BitFlow.EFCore.SqlServer/   # SQL Server provider implementation
├── Xpleria.BitFlow.SourceGenerators/   # Generic arity source generator support
├── xpleria-bit-flow/                   # TypeScript client models, services, and stores
└── test/
   └── Xpleria.BitFlow.UnitTests/       # Dedicated unit test project for core library validation
```

### Core Components Summary

| Component / Package | Description |
| :--- | :--- |
| **`IBaseModel` / `IDataModel<TKey>`** | Base contracts for domain models requiring identity keys and `LastUpdated` timestamps. |
| **`IDataProvider<TKey, TDataType>`** | Generic CRUD and query contracts for decoupled data fetching and persistence. |
| **`EntityTable<TKey, TEntity, TDbContext>`** | EF Core table abstraction for relational queries and operations. |
| **`AddQueueProcessor`** | Background queue processor for batching add operations and event propagation. |
| **`xpleria-bit-flow` (TS)** | Frontend package containing TypeScript DTOs, stores, and sync services. |

---

## 🛠️ Getting Started

### Prerequisites

- [.NET SDK 8.0 or newer](https://dotnet.microsoft.com/download) for local build/tests
- [Node.js](https://nodejs.org/) (v18+ recommended for TypeScript client work)

### Installation (.NET)

Add the required projects or NuGet packages to your application:

```bash
# Core abstractions and implementations
dotnet add package Xpleria.BitFlow
dotnet add package Xpleria.BitFlow.Abstractions
# SignalR real-time server
dotnet add package Xpleria.BitFlow.SignalR

# EF Core database backends (select required provider)
dotnet add package Xpleria.BitFlow.EFCore.Sqlite
dotnet add package Xpleria.BitFlow.EFCore.PostgreSQL
dotnet add package Xpleria.BitFlow.EFCore.MySql
dotnet add package Xpleria.BitFlow.EFCore.SqlServer
```

---

## ✅ Test Project

The repository includes a dedicated unit test project:

```text
test/
└── Xpleria.BitFlow.UnitTests/
```

Run the full test suite from the repository root:

```bash
dotnet test Xpleria.BitFlow.slnx --nologo
```

Release validation with warnings treated as errors:

```bash
dotnet test Xpleria.BitFlow.slnx -c Release --nologo
```

---

## 💻 Usage Example

### 1. Defining a Data Model

```csharp
using System;
using Xpleria.BitFlow;

public class Product : DataModel<Guid>
{
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
}
```

### 2. Working with Data Providers

```csharp
using Xpleria.BitFlow.Providers;

var newProduct = new Product
{
    Id = Guid.NewGuid(),
    Name = "Smart Watch",
    Price = 299.99m,
};

// Example: add to an in-memory provider
var provider = new MemoryDataProvider<Guid, Product, EmptyDataReceiver<Product>, DataStore<Guid, Product>, StateProvider<Product>>(
    new Container(),
    NullLogger<MemoryDataProvider<Guid, Product, EmptyDataReceiver<Product>, DataStore<Guid, Product>, StateProvider<Product>>>.Instance);

provider.Add(newProduct);
```

### 3. EF Core Entity Table Integration

```csharp
using Microsoft.EntityFrameworkCore;
using Xpleria.BitFlow.EFCore;

public class AppDbContext : DbContext
{
    public DbSet<Product> Products { get; set; } = null!;
}

var entityTable = new ExampleEntityTable<Guid, Product, AppDbContext>(container, logger, new TableConfig(true, true));
```

---

## 🔧 Building the Project

### Building the .NET Solution

```bash
dotnet build Xpleria.BitFlow.slnx --nologo
```

To compile in Release mode with warnings treated as errors:

```bash
dotnet build Xpleria.BitFlow.slnx -c Release --nologo
```

### Building the TypeScript Client

Navigate to `src/xpleria-bit-flow`:

```bash
cd src/xpleria-bit-flow
npm install
npm run build
```

---

## 📄 License & Credits

- **Author**: Neil Patrao ([Xpleria.com](https://xpleria.com))
- **Copyright**: (c) 2021-2026 Neil Patrao.
- **License**: [MIT](LICENSE).
