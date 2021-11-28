// -------------------------------------------------------------------------------
// <copyright file="IConnectedProvider.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.Providers
{
    /// <summary>
    /// An interface for provider that needs to be connected to an end point.
    /// </summary>
    public interface IConnectedProvider
    {
        /// <summary>
        /// Gets a value indicating whether the provider is connected.
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// Sets the connection status of the provider.
        /// </summary>
        /// <param name="connectionStatus">The connection status.</param>
        void SetConnectionStatus(bool connectionStatus);
    }
}
