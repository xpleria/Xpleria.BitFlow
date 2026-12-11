// -------------------------------------------------------------------------------
// <copyright file="TableConfig.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore.Config;

/// <summary>
/// A class for configuring the table properties.
/// </summary>
public class TableConfig : ITableConfig
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TableConfig"/> class.
    /// </summary>
    /// <param name="deleteAllowed">A value indicating whether the delete operation is permitted.</param>
    /// <param name="updateAllowed">A value indicating whether the update operation is permitted.</param>
    /// <param name="softDelete">A value indicating whether provider deletes mark the entity deleted instead of removing it.</param>
    public TableConfig(bool deleteAllowed, bool updateAllowed, bool softDelete = false)
    {
        this.DeleteAllowed = deleteAllowed;
        this.UpdateAllowed = updateAllowed;
        this.SoftDelete = softDelete;
    }

    /// <inheritdoc/>
    public bool DeleteAllowed { get; }

    /// <inheritdoc/>
    public bool UpdateAllowed { get; }

    /// <inheritdoc/>
    public bool SoftDelete { get; }
}
