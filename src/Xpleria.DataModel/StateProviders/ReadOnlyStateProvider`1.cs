// -------------------------------------------------------------------------------
// <copyright file="ReadOnlyStateProvider`1.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.StateProviders
{
    using System.Collections.Generic;

    /// <summary>
    /// The base class for a state provider.
    /// </summary>
    /// <typeparam name="TDataType">The type of the model for which the state is managed.</typeparam>
    public class ReadOnlyStateProvider<TDataType> : StateProvider, IReadOnlyStateProvider<TDataType>
    {
        /// <inheritdoc/>
        public virtual void Added(TDataType dataObject)
        {
        }
        
        /// <inheritdoc/>
        public virtual void AddedRange(IList<TDataType> dataObjects)
        {
        }

        /// <inheritdoc/>
        public virtual void InitialList(IList<TDataType> dataObjects)
        {
        }
    }
}
