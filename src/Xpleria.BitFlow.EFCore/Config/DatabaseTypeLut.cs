// -------------------------------------------------------------------------------
// <copyright file="DatabaseTypeLut.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore.Config;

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
