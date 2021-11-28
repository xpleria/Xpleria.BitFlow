// -------------------------------------------------------------------------------
// <copyright file="SqlServerSelector.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.EFCore
{
    using System;
    using Microsoft.EntityFrameworkCore;
    using Xpleria.DataModel.EFCore.Config;

    /// <summary>
    /// A class that can be injected to select the SqlServer Database.
    /// </summary>
    public class SqlServerSelector : IDbSelector
    {
        /// <inheritdoc/>
        public Action<DbContextOptionsBuilder, IDatabaseConfig> SelectDatabase { get; } = (dbContextOptions, databaseConfig) => dbContextOptions.UseSqlServer(databaseConfig.ConnectionString);
    }
}
