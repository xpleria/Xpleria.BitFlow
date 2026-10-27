// -------------------------------------------------------------------------------
// <copyright file="PostgreSqlSelector.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore;

using System;
using Microsoft.EntityFrameworkCore;
using Xpleria.BitFlow.EFCore.Config;

/// <summary>
/// A class that can be injected to select the MySQL Database.
/// </summary>
public class PostgreSqlSelector : IDbSelector
{
    /// <inheritdoc/>
    public Action<DbContextOptionsBuilder, IDatabaseConfig> SelectDatabase { get; } = (dbContextOptions, databaseConfig) => dbContextOptions.UseNpgsql(databaseConfig.ConnectionString);
}
