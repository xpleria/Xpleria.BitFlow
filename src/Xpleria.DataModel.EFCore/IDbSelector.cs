// -------------------------------------------------------------------------------
// <copyright file="IDbSelector.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.EFCore
{
    using System;
    using Microsoft.EntityFrameworkCore;
    using Xpleria.DataModel.EFCore.Config;

    /// <summary>
    /// An interface for a database selector class.
    /// </summary>
    public interface IDbSelector
    {
        /// <summary>
        /// Gets the action the selects the database.
        /// </summary>
        Action<DbContextOptionsBuilder, IDatabaseConfig> SelectDatabase { get; }
    }
}
