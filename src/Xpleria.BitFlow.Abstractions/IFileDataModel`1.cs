// -------------------------------------------------------------------------------
// <copyright file="IFileDataModel`1.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow;

/// <summary>
/// An interface for a database entity.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
public interface IFileDataModel<TKey> : IDataModel<TKey>
{
    /// <summary>
    /// Gets or sets the file name.
    /// </summary>
    string FileName { get; set; }
}
