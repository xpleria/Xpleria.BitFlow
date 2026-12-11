// -------------------------------------------------------------------------------
// <copyright file="DataProvider`4.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Xpleria.BitFlow.Receivers;
using Xpleria.BitFlow.SourceGeneration;
using Xpleria.BitFlow.StateProviders;

/// <summary>
/// The base class for a provider of a read-only type of data.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
/// <typeparam name="TDataType">The type of data that the provider manages.</typeparam>
/// <typeparam name="TReceiver">The type of the receiver for the data type.</typeparam>
/// <typeparam name="TStateProvider">The type of the state provider that manages the state for the data type.</typeparam>
/// <remarks>
/// Initializes a new instance of the <see cref="DataProvider{TKey, TDataType, TReceiver, TStateProvider}"/> class.
/// </remarks>
/// <param name="serviceProvider">The dependency injection service provider.</param>
/// <param name="logger">The logging service.</param>
[GenerateGenericArity(
    receiver: "global::Xpleria.BitFlow.Receivers.IDataReceiver<TDataType>",
    stateProvider: "global::Xpleria.BitFlow.StateProviders.IStateProvider<TDataType>")]
public abstract class DataProvider<TKey, TDataType, TReceiver, TStateProvider>(IServiceProvider serviceProvider, ILogger<DataProvider<TKey, TDataType, TReceiver, TStateProvider>> logger)
    : ReadOnlyDataProvider<TKey, TDataType, TReceiver, TStateProvider>(serviceProvider, logger), IDataProvider<TKey, TDataType>
    where TReceiver : IDataReceiver<TDataType>
    where TStateProvider : IStateProvider<TDataType>
{
    /// <inheritdoc/>
    public abstract Task<bool> DeleteAsync(TKey id, CancellationToken cancellationToken = default);

    /// <inheritdoc/>
    public abstract Task<TDataType?> GetOneAsync(TKey id, CancellationToken cancellationToken = default);

    /// <inheritdoc/>
    public abstract Task<bool> UpdateAsync(TDataType dataObject, CancellationToken cancellationToken = default);
}
