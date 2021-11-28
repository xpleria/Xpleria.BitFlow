// -------------------------------------------------------------------------------
// <copyright file="BaseModel.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel
{
    using System;

    /// <summary>
    /// The base class for a DTO.
    /// </summary>
    public class BaseModel : IBaseModel
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BaseModel"/> class.
        /// </summary>
        public BaseModel()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="BaseModel"/> class.
        /// </summary>
        /// <param name="lastUpdated">The timestamp at which the DTO was last updated.</param>
        public BaseModel(DateTime lastUpdated)
        {
            this.LastUpdated = lastUpdated;
        }

        /// <inheritdoc/>
        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
    }
}
