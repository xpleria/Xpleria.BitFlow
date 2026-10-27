Xpleria.BitFlow
A high-performance, modular data provider and state synchronization framework for .NET and TypeScript.

.NET C# Version

🌟 Overview
Xpleria.BitFlow is an enterprise-grade data management, persistence, and state synchronization framework for .NET applications. It provides a unified data access abstraction over In-Memory caching, file-backed storage, and Entity Framework Core relational databases (SQLite, PostgreSQL, MySQL, SQL Server), paired with TypeScript client bindings for frontend synchronization.

🚀 Key Features
Unified Data Provider Model: Consistent interfaces (IDataProvider, IReadOnlyDataProvider, IFileDataProvider) across in-memory, file-backed, and database-backed implementations.
EF Core Integration: Native support for Entity Framework Core with provider packages for:
📄 SQLite (Xpleria.BitFlow.EFCore.Sqlite)
🐘 PostgreSQL (Xpleria.BitFlow.EFCore.PostgreSQL)
🐬 MySQL (Xpleria.BitFlow.EFCore.MySql)
🗄️ SQL Server (Xpleria.BitFlow.EFCore.SqlServer)
Real-Time State & Synchronization: Background queue processing and state provider hooks for coordinated updates via AddQueueProcessor.
TypeScript Client Bindings: Frontend DTOs, services, and state stores in src/xpleria-bit-flow.
Extensible & DI-Ready: Clean abstractions designed for Microsoft.Extensions.DependencyInjection and Lamar-based container integration.
Multi-Targeting: Targets .NET 6.0, .NET 7.0, .NET 8.0, .NET 9.0, and .NET 10.0.
