// -------------------------------------------------------------------------------
// <copyright file="IQueuedProvider`1.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.Providers
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A generic interface for a data source.
    /// </summary>
    /// <typeparam name="TDataType">The type of data stored in the data source.</typeparam>
    public interface IQueuedProvider<TDataType>
    {
        /// <summary>
        /// Enqueues the data to be added.
        /// </summary>
        /// <param name="dataObject">The data to be added.</param>
        void EnqueueAdd(TDataType dataObject);
    }
}
