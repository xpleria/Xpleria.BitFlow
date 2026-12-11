// -------------------------------------------------------------------------------
// <copyright file="IBaseModel.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow;

using System;

/// <summary>
/// An interface for a database entity.
/// </summary>
public interface IBaseModel
{
    /// <summary>
    /// Gets or sets the Last Updated value of the entity.
    /// </summary>
    DateTime LastUpdated { get; set; }
}
