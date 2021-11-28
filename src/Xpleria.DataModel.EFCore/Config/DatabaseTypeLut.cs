// -------------------------------------------------------------------------------
// <copyright file="DatabaseTypeLut.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.EFCore.Config
{
    /// <summary>
    /// The enum for database types.
    /// </summary>
    public enum DatabaseTypeLut
    {
        /// <summary>
        /// The type of the database is MySQL.
        /// </summary>
        MySql,

        /// <summary>
        /// The type of the database is SQLite.
        /// </summary>
        Sqlite,

        /// <summary>
        /// The type of the database is Microsoft SQL Server.
        /// </summary>
        SqlServer,
    }
}
