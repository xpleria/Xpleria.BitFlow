// -------------------------------------------------------------------------------
// <copyright file="TableConfig.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.EFCore.Config
{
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
        public TableConfig(bool deleteAllowed, bool updateAllowed)
        {
            this.DeleteAllowed = deleteAllowed;
            this.UpdateAllowed = updateAllowed;
        }

        /// <inheritdoc/>
        public bool DeleteAllowed { get; }

        /// <inheritdoc/>
        public bool UpdateAllowed { get; }
    }
}
