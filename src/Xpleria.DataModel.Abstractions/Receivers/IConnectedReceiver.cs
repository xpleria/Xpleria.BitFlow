// -------------------------------------------------------------------------------
// <copyright file="IConnectedReceiver.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.Receivers
{
    /// <summary>
    /// An interface for provider that needs to be connected to an end point.
    /// </summary>
    public interface IConnectedReceiver
    {
        /// <summary>
        /// A callback method that is called when the connection status of the provider is updated.
        /// </summary>
        /// <param name="connectionStatus">The connection status.</param>
        void ConnectionStatusUpdated(bool connectionStatus);
    }
}
