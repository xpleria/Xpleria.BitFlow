// -------------------------------------------------------------------------------
// <copyright file="ReadOnlyDataHub`2.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

#pragma warning disable VSTHRD200 // Hub method names are fixed by the wire contract.

namespace Xpleria.BitFlow.SignalR;

using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Xpleria.BitFlow.Providers;

/// <summary>Exposes read and add operations for one model type over SignalR.</summary>
/// <typeparam name="TKey">The model key type.</typeparam>
/// <typeparam name="TDataType">The model type.</typeparam>
public class ReadOnlyDataHub<TKey, TDataType> : Hub
    where TDataType : IBaseModel
{
    private readonly IReadOnlyDataProvider<TKey, TDataType> provider;
    private readonly ILogger logger;

    /// <summary>Initializes a new instance of the <see cref="ReadOnlyDataHub{TKey, TDataType}"/> class.</summary>
    /// <param name="provider">The data provider.</param>
    /// <param name="logger">The error logger.</param>
    public ReadOnlyDataHub(IReadOnlyDataProvider<TKey, TDataType> provider, ILogger<ReadOnlyDataHub<TKey, TDataType>> logger)
    {
        this.provider = provider;
        this.logger = logger;
    }

    /// <summary>Returns all models.</summary>
    /// <returns>The models.</returns>
    public virtual Task<TDataType[]> GetAll() => this.ExecuteAsync(async () =>
    {
        var result = new List<TDataType>();
        await foreach (var item in this.provider.GetAllAsync(this.Context.ConnectionAborted).ConfigureAwait(false))
        {
            result.Add(item);
        }

        return result.ToArray();
    });

    /// <summary>Returns models after a timestamp in ascending order, optionally limited.</summary>
    /// <param name="lastUpdated">Exclusive lower timestamp, or null.</param>
    /// <param name="count">Maximum count, or zero or less for all.</param>
    /// <returns>The matching models.</returns>
    public virtual async Task<TDataType[]> GetMultiple(DateTime? lastUpdated, int count)
    {
        var all = await this.GetAll().ConfigureAwait(false);
        var query = all.Where(item => !lastUpdated.HasValue || item.LastUpdated > lastUpdated.Value).OrderBy(item => item.LastUpdated);
        return (count > 0 ? query.Take(count) : query).ToArray();
    }

    /// <summary>Adds a model.</summary>
    /// <param name="item">The model to add.</param>
    /// <returns>The generated key.</returns>
    public virtual Task<TKey> Add(TDataType item) => this.ExecuteAsync(() => this.provider.AddAsync(item, this.Context.ConnectionAborted));

    /// <summary>Adds models.</summary>
    /// <param name="items">The models to add.</param>
    /// <returns>The number added.</returns>
    public virtual Task<int> AddRange(TDataType[] items) => this.ExecuteAsync(() => this.provider.AddRangeAsync(items, this.Context.ConnectionAborted));

    /// <inheritdoc/>
    public override async Task OnConnectedAsync()
    {
        var caller = this.Clients.Caller;
        var aborted = this.Context.ConnectionAborted;
        if (this.provider is IOrderedSnapshotSource<TDataType> ordered)
        {
            // The snapshot is taken inside the gate and sent from the notification queue, so the
            // caller gets every broadcast for a write in the snapshot before InitialList and every
            // later one after it: no write is lost or overwritten by a stale list.
            await this.ExecuteAsync(async () =>
            {
                await ordered.DeliverSnapshotInOrderAsync(
                    (items, ct) => caller.SendAsync("InitialList", items, ct),
                    aborted).ConfigureAwait(false);
                return true;
            }).ConfigureAwait(false);
        }
        else
        {
            var models = await this.GetAll().ConfigureAwait(false);
            await caller.SendAsync("InitialList", models, aborted).ConfigureAwait(false);
        }

        await base.OnConnectedAsync().ConfigureAwait(false);
    }

    /// <summary>Logs provider errors and returns a safe hub error.</summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="action">The provider operation.</param>
    /// <returns>The operation result.</returns>
    protected async Task<TResult> ExecuteAsync<TResult>(Func<Task<TResult>> action)
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "BitFlow hub operation failed");
            throw new HubException("The operation failed.");
        }
    }
}
