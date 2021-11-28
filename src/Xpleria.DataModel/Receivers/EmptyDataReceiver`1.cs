// -------------------------------------------------------------------------------
// <copyright file="EmptyDataReceiver`1.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.Receivers
{
    /// <summary>
    /// A generic empty receiver.
    /// </summary>
    /// <typeparam name="TDataType">The type of data managed by the receiver.</typeparam>
    public class EmptyDataReceiver<TDataType> : EmptyReadOnlyDataReceiver<TDataType>, IDataReceiver<TDataType>
    {
        /// <inheritdoc/>
        public virtual void Deleted(TDataType dataObject)
        {
        }

        /// <inheritdoc/>
        public virtual void Updated(TDataType dataObject)
        {
        }
    }
}
