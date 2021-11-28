// -------------------------------------------------------------------------------
// <copyright file="IDatabaseConfig.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.EFCore.Config
{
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
}