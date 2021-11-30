// -------------------------------------------------------------------------------
// <copyright file="FileDataModel`1.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel
{
    using System;

    /// <summary>
    /// The base class for a data model.
    /// </summary>
    /// <typeparam name="TKey">The type of key used by the model.</typeparam>
    public abstract class FileDataModel<TKey> : DataModel<TKey>, IFileDataModel<TKey>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="FileDataModel{TKey}"/> class.
        /// </summary>
        /// <param name="id">The ID of the file data model object.</param>
        /// <param name="fileName">The name of the file.</param>
        protected FileDataModel(TKey id, string fileName)
            : base(id) => this.FileName = fileName;

        /// <inheritdoc/>
        public string FileName { get; set; }
    }
}
