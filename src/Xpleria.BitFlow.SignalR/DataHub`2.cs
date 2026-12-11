// -------------------------------------------------------------------------------
// <copyright file="DataHub`2.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

#pragma warning disable VSTHRD200 // Hub method names are fixed by the wire contract.

namespace Xpleria.BitFlow.SignalR;

using Microsoft.Extensions.Logging;
using Xpleria.BitFlow.Providers;

/// <summary>Exposes read and write operations for one model type over SignalR.</summary>
/// <typeparam name="TKey">The model key type.</typeparam>
/// <typeparam name="TDataType">The model type.</typeparam>
public class DataHub<TKey, TDataType> : ReadOnlyDataHub<TKey, TDataType>
    where TDataType : IBaseModel
{
    private readonly IDataProvider<TKey, TDataType> provider;

    /// <summary>Initializes a new instance of the <see cref="DataHub{TKey, TDataType}"/> class.</summary>
    /// <param name="provider">The data provider.</param>
    /// <param name="logger">The error logger.</param>
    public DataHub(IDataProvider<TKey, TDataType> provider, ILogger<ReadOnlyDataHub<TKey, TDataType>> logger)
        : base(provider, logger) => this.provider = provider;

    /// <summary>Updates a model.</summary>
    /// <param name="item">The replacement model.</param>
    /// <returns>Whether it was updated.</returns>
    public virtual Task<bool> Update(TDataType item) => this.ExecuteAsync(() => this.provider.UpdateAsync(item, this.Context.ConnectionAborted));

    /// <summary>Deletes a model.</summary>
    /// <param name="id">The model key.</param>
    /// <returns>Whether it was deleted.</returns>
    public virtual Task<bool> Delete(TKey id) => this.ExecuteAsync(() => this.provider.DeleteAsync(id, this.Context.ConnectionAborted));
}
