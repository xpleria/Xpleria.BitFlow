// -------------------------------------------------------------------------------
// <copyright file="IBaseEntity`1.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.DataModel.EFCore;

/// <summary>
/// An interface for a database entity.
/// </summary>
/// <typeparam name="TKey">The type of key used by the entity.</typeparam>
public interface IBaseEntity<TKey>
{
    /// <summary>
    /// Gets or sets the UID of the entity.
    /// </summary>
    TKey Id { get; set; }
}