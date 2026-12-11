// -------------------------------------------------------------------------------
// <copyright file="IDbSelector.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore;

using System;
using Microsoft.EntityFrameworkCore;
using Xpleria.BitFlow.EFCore.Config;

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
