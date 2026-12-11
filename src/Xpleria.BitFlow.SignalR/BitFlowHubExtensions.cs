// -------------------------------------------------------------------------------
// <copyright file="BitFlowHubExtensions.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.SignalR;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Xpleria.BitFlow.Receivers;

/// <summary>Registers and maps BitFlow SignalR hubs.</summary>
public static class BitFlowHubExtensions
{
    /// <summary>Registers SignalR and the broadcast receiver under its concrete and interface types.</summary>
    /// <typeparam name="THub">The mapped hub type.</typeparam>
    /// <typeparam name="TDataType">The model type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The updated registrations.</returns>
    public static IServiceCollection AddBitFlowHub<THub, TDataType>(this IServiceCollection services)
        where THub : Hub
    {
        services.AddSignalR();
        services.AddSingleton<HubBroadcastReceiver<THub, TDataType>>();
        services.AddSingleton<IDataReceiver<TDataType>>(sp => sp.GetRequiredService<HubBroadcastReceiver<THub, TDataType>>());
        services.AddSingleton<IReadOnlyDataReceiver<TDataType>>(sp => sp.GetRequiredService<HubBroadcastReceiver<THub, TDataType>>());
        return services;
    }

    /// <summary>Maps a BitFlow hub to a route.</summary>
    /// <typeparam name="THub">The hub type.</typeparam>
    /// <param name="endpoints">The endpoint routes.</param>
    /// <param name="pattern">The route pattern.</param>
    /// <returns>The hub endpoint convention builder.</returns>
    public static HubEndpointConventionBuilder MapBitFlowHub<THub>(this IEndpointRouteBuilder endpoints, string pattern)
        where THub : Hub => endpoints.MapHub<THub>(pattern);
}
