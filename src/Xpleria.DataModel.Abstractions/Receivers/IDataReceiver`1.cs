// -------------------------------------------------------------------------------
// <copyright file="IDataReceiver`1.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.Receivers
{
    /// <summary>
    /// A generic interface for all data receivers.
    /// </summary>
    /// <typeparam name="TDataType">The type of data managed by the receiver.</typeparam>
    public interface IDataReceiver<TDataType> : IReadOnlyDataReceiver<TDataType>
    {
        /// <summary>
        /// A callback method that is called in the event a data entry is deleted
        /// from the database corresponding to the given ID.
        /// </summary>
        /// <param name="dataObject">The data that was deleted.</param>
        void Deleted(TDataType dataObject);

        /// <summary>
        /// A callback method that is called when a data entry was updated in the
        /// database given by the ID in the data object.
        /// </summary>
        /// <param name="dataObject">The data that was updated.</param>
        void Updated(TDataType dataObject);
    }
}
