// -------------------------------------------------------------------------------
// <copyright file="PostgreSqlSelector.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.EFCore
{
    using System;
    using Microsoft.EntityFrameworkCore;
    using Xpleria.DataModel.EFCore.Config;

    /// <summary>
    /// A class that can be injected to select the MySQL Database.
    /// </summary>
    public class PostgreSqlSelector : IDbSelector
    {
        /// <inheritdoc/>
        public Action<DbContextOptionsBuilder, IDatabaseConfig> SelectDatabase { get; } = (dbContextOptions, databaseConfig) => dbContextOptions.UseNpgsql(databaseConfig.ConnectionString);
    }
}
