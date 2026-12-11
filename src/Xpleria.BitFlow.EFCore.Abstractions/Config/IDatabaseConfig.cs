// -------------------------------------------------------------------------------
// <copyright file="IDatabaseConfig.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore.Config;

/// <summary>
/// An interface for the database config.
/// </summary>
public interface IDatabaseConfig
{
    /// <summary>
    /// Gets or sets the connection string.
    /// </summary>
    string ConnectionString { get; set; }
}
