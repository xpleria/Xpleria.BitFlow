// -------------------------------------------------------------------------------
// <copyright file="DatabaseConfig.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore.Config;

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
