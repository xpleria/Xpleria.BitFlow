// -------------------------------------------------------------------------------
// <copyright file="IConnectedProvider.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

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
