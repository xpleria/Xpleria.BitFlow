// -------------------------------------------------------------------------------
// <copyright file="IConnectedReceiver.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Receivers;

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
