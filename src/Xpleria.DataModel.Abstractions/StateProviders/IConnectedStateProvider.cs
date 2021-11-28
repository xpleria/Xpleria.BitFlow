// -------------------------------------------------------------------------------
// <copyright file="IConnectedStateProvider.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.StateProviders
{
    /// <summary>
    /// The base interface for a state provider.
    /// </summary>
    public interface IConnectedStateProvider : IStateProvider
    {
        /// <summary>
        /// Gets or sets a value indicating whether the provider is connected.
        /// </summary>
        bool IsConnected { get; set; }
    }
}
