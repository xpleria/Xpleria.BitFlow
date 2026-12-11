// -------------------------------------------------------------------------------
// <copyright file="FileDataModel`1.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow;

using System;

/// <summary>
/// The base class for a data model.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
public class FileDataModel<TKey> : DataModel<TKey>, IFileDataModel<TKey>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FileDataModel{TKey}"/> class.
    /// </summary>
    /// <param name="id">The ID of the file data model object.</param>
    /// <param name="fileName">The name of the file.</param>
    public FileDataModel(TKey id, string fileName)
        : base(id) => this.FileName = fileName;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileDataModel{TKey}"/> class.
    /// </summary>
    /// <param name="id">The ID of the file data model object.</param>
    /// <param name="fileName">The name of the file.</param>
    /// <param name="lastUpdated">The timestamp at which the model was last updated.</param>
    public FileDataModel(TKey id, string fileName, DateTime lastUpdated)
        : base(id, lastUpdated) => this.FileName = fileName;

    /// <inheritdoc/>
    public string FileName { get; set; }
}
