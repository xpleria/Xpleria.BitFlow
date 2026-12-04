// -------------------------------------------------------------------------------
// <copyright file="ITableConfig.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore.Config;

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

    /// <summary>
    /// Gets a value indicating whether a provider delete marks the entity as deleted
    /// (<see cref="IEntity{TKey}.IsDeleted"/>) instead of removing the row.
    /// </summary>
    /// <remarks>Defaults to <see langword="false"/> (hard delete) so existing implementations keep their behaviour.</remarks>
    bool SoftDelete => false;
}
