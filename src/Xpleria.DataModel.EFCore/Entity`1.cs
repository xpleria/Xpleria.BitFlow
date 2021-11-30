// -------------------------------------------------------------------------------
// <copyright file="Entity`1.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.EFCore
{
    using System;
    using System.ComponentModel.DataAnnotations;
    using Xpleria.DataModel;

    /// <summary>
    /// The base class for a wrapper entity.
    /// </summary>
    /// <typeparam name="TKey">The type of the key of the entity.</typeparam>
    public abstract class Entity<TKey> : IEntity<TKey>
    {
        private DateTime lastUpdated = DateTime.UtcNow;

        /// <summary>
        /// Initializes a new instance of the <see cref="Entity{TKey}"/> class.
        /// </summary>
        /// <param name="id">The ID of the entity.</param>
        protected Entity(TKey id) => this.Id = id;

        /// <summary>
        /// Gets or sets the UID of the entity.
        /// </summary>
        [Key]
        public virtual TKey Id { get; set; }

        /// <inheritdoc/>
        public bool IsDeleted { get; set; }

        /// <summary>
        /// Gets or sets the last updated. Converts the value to universal time
        /// before setting it.
        /// </summary>
        public DateTime LastUpdated
        {
            get
            {
                return this.lastUpdated;
            }

            set
            {
                if (value.Equals(DateTime.MinValue))
                {
                    this.lastUpdated = DateTime.UtcNow;
                }
                else
                {
                    this.lastUpdated = value.ToUniversalTime();
                }
            }
        }
    }
}
