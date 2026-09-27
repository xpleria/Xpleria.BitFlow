// -------------------------------------------------------------------------------
// <copyright file="DataProvider`4.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

using Lamar;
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
/// <param name="container">The IoC Container.</param>
/// <param name="logger">The logging service.</param>
[GenerateGenericArity(
    receiver: "global::Xpleria.BitFlow.Receivers.IDataReceiver<TDataType>",
    stateProvider: "global::Xpleria.BitFlow.StateProviders.IStateProvider<TDataType>")]
public abstract class DataProvider<TKey, TDataType, TReceiver, TStateProvider>(IContainer container, ILogger<DataProvider<TKey, TDataType, TReceiver, TStateProvider>> logger)
    : ReadOnlyDataProvider<TKey, TDataType, TReceiver, TStateProvider>(container, logger), IDataProvider<TKey, TDataType>
    where TReceiver : IDataReceiver<TDataType>
    where TStateProvider : IStateProvider<TDataType>
{
    /// <inheritdoc/>
    public abstract bool Delete(TKey id);

    /// <inheritdoc/>
    public abstract TDataType? GetOne(TKey id);

    /// <inheritdoc/>
    public abstract bool Update(TDataType dataObject);
}