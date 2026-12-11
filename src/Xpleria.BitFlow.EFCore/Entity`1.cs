// -------------------------------------------------------------------------------
// <copyright file="Entity`1.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore;

using System;
using System.ComponentModel.DataAnnotations;

/// <summary>
/// The base class for a wrapper entity.
/// </summary>
/// <typeparam name="TKey">The type of the key of the entity.</typeparam>
/// <remarks>
/// Initializes a new instance of the <see cref="Entity{TKey}"/> class.
/// </remarks>
/// <param name="id">The ID of the entity.</param>
public abstract class Entity<TKey>(TKey id)
    : IEntity<TKey>
{
    private DateTime lastUpdated = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets the UID of the entity.
    /// </summary>
    [Key]
    public virtual TKey Id { get; set; } = id;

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
