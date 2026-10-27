// -------------------------------------------------------------------------------
// <copyright file="ReadOnlyDataProvider`4.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xpleria.BitFlow.Receivers;
using Xpleria.BitFlow.SourceGeneration;
using Xpleria.BitFlow.StateProviders;

/// <summary>
/// The base class for a provider of a read-only type of data.
/// </summary>
/// <typeparam name="TKey">The type of key to be used for the data provider.</typeparam>
/// <typeparam name="TDataType">The type of data that the provider manages.</typeparam>
/// <typeparam name="TReceiver">The type of the receiver for the data type.</typeparam>
/// <typeparam name="TStateProvider">The type of the state provider that manages the state for the data type.</typeparam>
[GenerateGenericArity(
    receiver: "global::Xpleria.BitFlow.Receivers.IReadOnlyDataReceiver<TDataType>",
    stateProvider: "global::Xpleria.BitFlow.StateProviders.IReadOnlyStateProvider<TDataType>")]
public abstract class ReadOnlyDataProvider<TKey, TDataType, TReceiver, TStateProvider> : IReadOnlyDataProvider<TKey, TDataType>
    where TReceiver : IReadOnlyDataReceiver<TDataType>
    where TStateProvider : IReadOnlyStateProvider<TDataType>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ReadOnlyDataProvider{TKey, TDataType, TReceiver, TStateProvider}"/> class.
    /// </summary>
    /// <param name="serviceProvider">The dependency injection service provider.</param>
    /// <param name="logger">The logging service.</param>
    /// <remarks>
    /// <see cref="InitializeStateVariables"/> is <em>not</em> invoked here: the state provider gate is
    /// async and a constructor cannot await it. Derived types that need initialization call
    /// <see cref="InitializeStateVariablesAsync"/> from their own async setup path.
    /// </remarks>
    protected ReadOnlyDataProvider(IServiceProvider serviceProvider, ILogger<ReadOnlyDataProvider<TKey, TDataType, TReceiver, TStateProvider>> logger)
    {
        this.ServiceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        this.Logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.StateProvider = this.ServiceProvider.GetRequiredService<TStateProvider>();

        // TODO: Add try catch
        this.Receivers = this.ServiceProvider.GetServices<TReceiver>().ToList();
    }

    /// <summary>
    /// Gets the dependency injection service provider.
    /// </summary>
    protected IServiceProvider ServiceProvider { get; }

    /// <summary>
    /// Gets the logging service.
    /// </summary>
    protected ILogger Logger { get; }

    /// <summary>
    /// Gets the receiver.
    /// </summary>
    protected IReadOnlyList<TReceiver> Receivers { get; }

    /// <summary>
    /// Gets the state provicer.
    /// </summary>
    protected TStateProvider StateProvider { get; }

    /// <inheritdoc/>
        public abstract Task<TKey> AddAsync(TDataType dataObject, CancellationToken cancellationToken = default);

        /// <inheritdoc/>
        public abstract Task<int> AddRangeAsync(IEnumerable<TDataType> dataObject, CancellationToken cancellationToken = default);

        /// <inheritdoc/>
            public abstract IAsyncEnumerable<TDataType> ExecuteQueryAsync(Func<IEnumerable<TDataType>, IEnumerable<TDataType>> query, CancellationToken cancellationToken = default);

        /// <inheritdoc/>
        public abstract IAsyncEnumerable<TDataType> GetAllAsync(CancellationToken cancellationToken = default);

        /// <inheritdoc/>
        public abstract IAsyncEnumerable<TDataType> WhereAsync(Func<TDataType, bool> predicate, CancellationToken cancellationToken = default);

    /// <summary>
    /// This method is called inside the state provider gate and is called only once.
    /// Override this method to initialize state provider properties.
    /// </summary>
    protected virtual void InitializeStateVariables()
    {
    }

    /// <summary>
    /// Runs <see cref="InitializeStateVariables"/> once, inside the state provider gate.
    /// Call this from an async setup path (constructor bodies cannot await).
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when initialization is done.</returns>
    protected virtual async Task InitializeStateVariablesAsync(CancellationToken cancellationToken = default)
    {
        if (this.StateProvider.StateVariablesInitialized)
        {
            return;
        }

        await this.StateProvider.InitAsync(
            () =>
            {
                this.InitializeStateVariables();
                return Task.CompletedTask;
            },
            cancellationToken).ConfigureAwait(false);
    }
}
