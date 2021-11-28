// -------------------------------------------------------------------------------
// <copyright file="IReadOnlyDataReceiver`1.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.Receivers
{
    using System.Collections.Generic;

    /// <summary>
    /// A generic interface for all data receivers.
    /// </summary>
    /// <typeparam name="TDataType">The type of data managed by the receiver.</typeparam>
    public interface IReadOnlyDataReceiver<TDataType>
    {
        /// <summary>
        /// A callback method that is called when data was added.
        /// </summary>
        /// <param name="dataObject">The data that was added.</param>
        void Added(TDataType dataObject);

        /// <summary>
        /// A callback method that is called when a list of data was added.
        /// </summary>
        /// <param name="dataObjects">The list of data objects that was added.</param>
        void AddedRange(IList<TDataType> dataObjects);

        /// <summary>
        /// A callback method that is called when the provider establishes connection
        /// or reconnects to the database.
        /// </summary>
        /// <param name="dataObjects">The list of data objects present in the database at the time of
        /// the connection.</param>
        void InitialList(IList<TDataType> dataObjects);
    }
}
