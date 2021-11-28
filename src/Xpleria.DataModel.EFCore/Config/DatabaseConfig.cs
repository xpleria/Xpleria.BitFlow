// -------------------------------------------------------------------------------
// <copyright file="DatabaseConfig.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.EFCore.Config
{
    /// <summary>
    /// The database config class.
    /// </summary>
    public class DatabaseConfig : IDatabaseConfig
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DatabaseConfig"/> class.
        /// </summary>
        /// <param name="connectionString">The database connection string.</param>
        public DatabaseConfig(string connectionString)
        {
            this.ConnectionString = connectionString;
        }

        /// <inheritdoc/>
        public string ConnectionString { get; set; } = string.Empty;
    }
}
