# Xpleria.BitFlow

> A high-performance, modular data provider and state synchronization framework for .NET and TypeScript.

[![.NET](https://img.shields.io/badge/.NET-6.0%20%7C%207.0%20%7C%208.0-512BD4)](https://dotnet.microsoft.com/)
[![C# Version](https://img.shields.io/badge/C%23-12.0-green.svg)](https://docs.microsoft.com/en-us/dotnet/csharp/)

---

## 🌟 Overview

**Xpleria.BitFlow** is an enterprise-grade data management, persistence, and state synchronization framework for .NET applications. It provides a unified data access abstraction over various storage backends—including In-Memory caching, File/JSON persistence, and Entity Framework Core relational databases (SQLite, PostgreSQL, MySQL, SQL Server)—paired with TypeScript client bindings for real-time frontend integration.

---

## 🚀 Key Features

- **Unified Data Provider Model**: Consistent interface (`IDataProvider`, `IReadOnlyDataProvider`, `IFileDataProvider`) across in-memory, disk file, and database backends.
- **EF Core Integration**: Native support for Entity Framework Core with specialized provider packages for:
  - 📄 **SQLite** (`Xpleria.BitFlow.EFCore.Sqlite`)
  - 🐘 **PostgreSQL** (`Xpleria.BitFlow.EFCore.PostgreSQL`)
  - 🐬 **MySQL** (`Xpleria.BitFlow.EFCore.MySql`)
  - 🗄️ **SQL Server** (`Xpleria.BitFlow.EFCore.SqlServer`)
- **Real-Time State & Synchronization**: Synchronize state across background workers, receivers, and stores with queue processors (`AddQueueProcessor`).
- **TypeScript Client Bindings**: Native TypeScript frontend models, services, and state stores (`xpleria-bit-flow`) to seamlessly sync client state.
- **Extensible & DI-Ready**: Clean abstractions designed for `Microsoft.Extensions.DependencyInjection` and IoC container integrations.
- **Multi-Targeting**: Targets **.NET 6.0**, **.NET 7.0**, and **.NET 8.0**.

---

## 🏗️ Architecture & Project Structure

The solution is organized into modular assemblies:

```
src/
├── Xpleria.BitFlow.Abstractions/       # Core interfaces (IBaseModel, IDataModel, IDataProvider, etc.)
├── Xpleria.BitFlow/                    # Standard implementations (Memory & File DataProviders, Queues)
├── Xpleria.BitFlow.EFCore.Abstractions/# Database abstractions & IDbSelector interface
├── Xpleria.BitFlow.EFCore/             # Base EntityTable and DbProvider implementations for EF Core
├── Xpleria.BitFlow.EFCore.Sqlite/      # EF Core SQLite provider implementation
├── Xpleria.BitFlow.EFCore.PostgreSQL/  # EF Core PostgreSQL provider implementation
├── Xpleria.BitFlow.EFCore.MySql/       # EF Core MySQL provider implementation
├── Xpleria.BitFlow.EFCore.SqlServer/   # EF Core SQL Server provider implementation
└── xpleria-bit-flow/                   # TypeScript client models, services, and state stores
```

### Core Components Summary

| Component / Package | Description |
| :--- | :--- |
| **`IBaseModel` / `IDataModel<TKey>`** | Base contracts for domain models requiring identity keys and `LastUpdated` timestamps. |
| **`IDataProvider<TKey, TDataType>`** | Generic CRUD and query contracts for decoupled data fetching and persistence. |
| **`EntityTable<TKey, TEntity, TDbContext>`** | EF Core entity table abstraction for relational database queries and operations. |
| **`AddQueueProcessor`** | Background queue processor for batching change items and event propagation. |
| **`xpleria-bit-flow` (TS)** | Frontend client package containing TypeScript DTOs, stores, and sync services. |

---

## 🛠️ Getting Started

### Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (or .NET 6/7)
- [Node.js](https://nodejs.org/) (v18+ recommended for TypeScript client work)

### Installation (.NET)

Add the required projects or NuGet packages to your application:

```bash
# Core Abstractions & Implementations
dotnet add package Xpleria.BitFlow
dotnet add package Xpleria.BitFlow.Abstractions

# EF Core Database Backends (select required provider)
dotnet add package Xpleria.BitFlow.EFCore.Sqlite
dotnet add package Xpleria.BitFlow.EFCore.PostgreSQL
dotnet add package Xpleria.BitFlow.EFCore.MySql
dotnet add package Xpleria.BitFlow.EFCore.SqlServer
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

// In-Memory Data Provider usage
var memoryProvider = new MemoryDataProvider<Guid, Product>(/* dependencies */);

var newProduct = new Product 
{ 
    Id = Guid.NewGuid(), 
    Name = "Smart Watch", 
    Price = 299.99m 
};

// Add model to provider
memoryProvider.Add(newProduct);
```

### 3. EF Core Entity Table Integration

```csharp
using Xpleria.BitFlow.EFCore;

public class AppDbContext : DbContext
{
    public DbSet<Product> Products { get; set; } = null!;
}

// EntityTable wraps EF Core DbSet with BitFlow capabilities
var entityTable = new EntityTable<Guid, Product, AppDbContext>(dbContext);
```

---

## 🔧 Building the Project

### Building the .NET Solution

To build all projects in Debug mode:

```bash
dotnet build Xpleria.BitFlow.sln
```

To compile in Release mode and generate NuGet packages:

```bash
dotnet build Xpleria.BitFlow.sln -c Release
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
- **Copyright**: (c) 2021-2024 Neil Patrao. All rights reserved.
