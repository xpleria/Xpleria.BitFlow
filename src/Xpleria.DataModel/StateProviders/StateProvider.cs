// -------------------------------------------------------------------------------
// <copyright file="StateProvider.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.StateProviders
{
    using System;

    /// <summary>
    /// The base class for a state provider.
    /// </summary>
    public abstract class StateProvider : IStateProvider
    {
        private readonly object syncObject = new ();

        /// <inheritdoc/>
        public bool StateVariablesInitialized { get; private set; }

        /// <inheritdoc/>
        public void ExecuteThreadSafe(Action action)
        {
            lock (this.syncObject)
            {
                action?.Invoke();
            }
        }

        /// <inheritdoc/>
        public TReturn ExecuteThreadSafe<TReturn>(Func<TReturn> func)
        {
            lock (this.syncObject)
            {
                return func.Invoke();
            }
        }

        /// <inheritdoc/>
        public void Init(Action action)
        {
            lock (this.syncObject)
            {
                this.StateVariablesInitialized = true;
                action?.Invoke();
                this.OnInit();
            }
        }

        /// <summary>
        /// A method called when the state provider is being initialized.
        /// </summary>
        protected virtual void OnInit()
        {
        }
    }
}
