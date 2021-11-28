// -------------------------------------------------------------------------------
// <copyright file="ITableConfig.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.EFCore.Config
{
    /// <summary>
    /// An interface for configuring the table properties.
    /// </summary>
    public interface ITableConfig
    {
        /// <summary>
        /// Gets a value indicating whether deleting the entity is allowed.
        /// </summary>
        bool DeleteAllowed { get; }

        /// <summary>
        /// Gets a value indicating whether updating the entity is allowed.
        /// </summary>
        bool UpdateAllowed { get; }
    }
}
