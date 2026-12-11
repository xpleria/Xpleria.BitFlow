// -------------------------------------------------------------------------------
// <copyright file="Entity.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore;

using System;
using System.ComponentModel.DataAnnotations;

/// <summary>
/// The base class for a wrapper entity.
/// </summary>
public abstract class Entity : Entity<Guid>, IEntity
{
    private Guid id = Guid.NewGuid();

    /// <summary>
    /// Initializes a new instance of the <see cref="Entity"/> class.
    /// property.
    /// </summary>
    protected Entity()
        : base(Guid.NewGuid())
    {
    }

    /// <summary>
    /// Gets or sets the UID of the entity.
    /// </summary>
    [Key]
    public override Guid Id
    {
        get
        {
            return this.id;
        }

        set
        {
            if (value.Equals(Guid.Empty))
            {
                return;
            }

            this.id = value;
        }
    }
}
