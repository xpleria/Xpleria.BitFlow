// -------------------------------------------------------------------------------
// <copyright file="IBaseEntity`1.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.EFCore
{
    /// <summary>
    /// An interface for a database entity.
    /// </summary>
    public interface IBaseEntity<TKey>
    {
        /// <summary>
        /// Gets the UID of the entity.
        /// </summary>
        TKey Id { get; set; }
    }
}