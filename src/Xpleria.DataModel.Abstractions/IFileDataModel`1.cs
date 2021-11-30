// -------------------------------------------------------------------------------
// <copyright file="IFileDataModel`1.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel
{
    using System;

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
}
