// -------------------------------------------------------------------------------
// <copyright file="IConnectedStateProvider.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.StateProviders;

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
