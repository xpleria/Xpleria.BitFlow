// -------------------------------------------------------------------------------
// <copyright file="StateProvider.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.StateProviders;

using System;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// The base class for a state provider.
/// </summary>
public abstract class StateProvider : IStateProvider, IDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly AsyncLocal<bool> gateHeld = new();

    /// <inheritdoc/>
    public bool StateVariablesInitialized { get; private set; }

    /// <inheritdoc/>
    public void Dispose() => this.gate.Dispose();

    /// <inheritdoc/>
    /// <remarks>
    /// <see cref="SemaphoreSlim"/> is not reentrant, whereas the <c>lock</c> (<see cref="Monitor"/>)
    /// it replaced was. A call made from within the gate on the same logical flow — for example a
    /// state-provider override that calls back into a gated provider method — is allowed to proceed
    /// without re-acquiring the gate so that it cannot deadlock.
    /// </remarks>
    public async Task ExecuteThreadSafeAsync(Func<Task> action, CancellationToken cancellationToken = default)
    {
        if (this.gateHeld.Value)
        {
            if (action is not null)
            {
                await action().ConfigureAwait(false);
            }

            return;
        }

        await this.gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            this.gateHeld.Value = true;
            if (action is not null)
            {
                await action().ConfigureAwait(false);
            }
        }
        finally
        {
            this.gateHeld.Value = false;
            this.gate.Release();
        }
    }

    /// <inheritdoc/>
    public async Task<TReturn> ExecuteThreadSafeAsync<TReturn>(Func<Task<TReturn>> func, CancellationToken cancellationToken = default)
    {
        if (this.gateHeld.Value)
        {
            return func is null ? default! : await func().ConfigureAwait(false);
        }

        await this.gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            this.gateHeld.Value = true;
            return func is null ? default! : await func().ConfigureAwait(false);
        }
        finally
        {
            this.gateHeld.Value = false;
            this.gate.Release();
        }
    }

    /// <inheritdoc/>
    public Task InitAsync(Func<Task> action, CancellationToken cancellationToken = default) => this.ExecuteThreadSafeAsync(
        async () =>
        {
            this.StateVariablesInitialized = true;
            if (action is not null)
            {
                await action().ConfigureAwait(false);
            }

            this.OnInit();
        },
        cancellationToken);

    /// <summary>
    /// A method called when the state provider is being initialized.
    /// </summary>
    protected virtual void OnInit()
    {
    }
}
