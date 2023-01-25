// -------------------------------------------------------------------------------
// <copyright file="IEntity`1.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.DataModel.EFCore;

using System;

/// <summary>
/// An interface for a database entity.
/// </summary>
/// <typeparam name="TKey">The type of key used by the entity.</typeparam>
public interface IEntity<TKey> : IBaseEntity<TKey>
{
    /// <summary>
    /// Gets or sets a value indicating whether the entity is deleted.
    /// </summary>
    bool IsDeleted { get; set; }

    /// <summary>
    /// Gets the Last Updated value of the entity.
    /// </summary>
    DateTime LastUpdated { get; }
}