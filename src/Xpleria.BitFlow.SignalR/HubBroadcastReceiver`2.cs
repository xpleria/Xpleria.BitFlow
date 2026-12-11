// -------------------------------------------------------------------------------
// <copyright file="HubBroadcastReceiver`2.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.SignalR;

using Microsoft.AspNetCore.SignalR;
using Xpleria.BitFlow.Receivers;

/// <summary>Broadcasts provider notifications to every connection of a hub.</summary>
/// <typeparam name="THub">The mapped hub type.</typeparam>
/// <typeparam name="TDataType">The model type.</typeparam>
public class HubBroadcastReceiver<THub, TDataType> : IDataReceiver<TDataType>
    where THub : Hub
{
    private readonly IHubContext<THub> hub;

    /// <summary>Initializes a new instance of the <see cref="HubBroadcastReceiver{THub, TDataType}"/> class.</summary>
    /// <param name="hub">The hub context.</param>
    public HubBroadcastReceiver(IHubContext<THub> hub) => this.hub = hub;

    /// <inheritdoc/>
    public virtual Task AddedAsync(TDataType dataObject, CancellationToken cancellationToken = default) => this.hub.Clients.All.SendAsync("Added", dataObject, cancellationToken);

    /// <inheritdoc/>
    public virtual Task AddedRangeAsync(IList<TDataType> dataObjects, CancellationToken cancellationToken = default) => this.hub.Clients.All.SendAsync("AddedRange", dataObjects, cancellationToken);

    /// <inheritdoc/>
    public virtual Task UpdatedAsync(TDataType dataObject, CancellationToken cancellationToken = default) => this.hub.Clients.All.SendAsync("Updated", dataObject, cancellationToken);

    /// <inheritdoc/>
    public virtual Task DeletedAsync(TDataType dataObject, CancellationToken cancellationToken = default) => this.hub.Clients.All.SendAsync("Deleted", dataObject, cancellationToken);

    /// <inheritdoc/>
    public virtual Task InitialListAsync(IList<TDataType> dataObjects, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
