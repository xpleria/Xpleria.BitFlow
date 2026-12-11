// -------------------------------------------------------------------------------
// <copyright file="SqliteSelector.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore;

using System;
using Microsoft.EntityFrameworkCore;
using Xpleria.BitFlow.EFCore.Config;

/// <summary>
/// A class that can be injected to select the SQLite Database.
/// </summary>
public class SqliteSelector : IDbSelector
{
    /// <inheritdoc/>
    public Action<DbContextOptionsBuilder, IDatabaseConfig> SelectDatabase { get; } = (dbContextOptions, databaseConfig) => dbContextOptions.UseSqlite(databaseConfig.ConnectionString);
}
