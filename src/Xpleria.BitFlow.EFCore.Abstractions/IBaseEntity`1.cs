// -------------------------------------------------------------------------------
// <copyright file="IBaseEntity`1.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore;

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
