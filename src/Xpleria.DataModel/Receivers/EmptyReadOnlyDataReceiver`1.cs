// -------------------------------------------------------------------------------
// <copyright file="EmptyReadOnlyDataReceiver`1.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.Receivers
{
    using System.Collections.Generic;

    /// <summary>
    /// A generic empty receiver.
    /// </summary>
    /// <typeparam name="TDataType">The type of data managed by the receiver.</typeparam>
    public class EmptyReadOnlyDataReceiver<TDataType> : IReadOnlyDataReceiver<TDataType>
    {
        /// <inheritdoc/>
        public void Added(TDataType dataObject)
        {
        }

        /// <inheritdoc/>
        public void AddedRange(IList<TDataType> dataObjects)
        {
        }

        /// <inheritdoc/>
        public void InitialList(IList<TDataType> dataObjects)
        {
        }
    }
}
