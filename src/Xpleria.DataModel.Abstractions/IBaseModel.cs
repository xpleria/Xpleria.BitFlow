// -------------------------------------------------------------------------------
// <copyright file="IBaseModel.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel
{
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
}