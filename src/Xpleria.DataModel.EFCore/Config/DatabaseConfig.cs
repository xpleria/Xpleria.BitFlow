// -------------------------------------------------------------------------------
// <copyright file="DatabaseConfig.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.DataModel.EFCore.Config;

/// <summary>
/// The database config class.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="DatabaseConfig"/> class.
/// </remarks>
/// <param name="connectionString">The database connection string.</param>
public class DatabaseConfig(string connectionString)
    : IDatabaseConfig
{
    /// <inheritdoc/>
    public string ConnectionString { get; set; } = connectionString;
}