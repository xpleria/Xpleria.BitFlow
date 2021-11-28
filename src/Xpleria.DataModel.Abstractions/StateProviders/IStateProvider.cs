// -------------------------------------------------------------------------------
// <copyright file="IStateProvider.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.StateProviders
{
    using System;

    /// <summary>
    /// The base interface for a state provider.
    /// </summary>
    public interface IStateProvider
    {
        /// <summary>
        /// Gets a value indicating whether the sensor state variables are initialized.
        /// </summary>
        bool StateVariablesInitialized { get; }

        /// <summary>
        /// Executes the action in a thread-safe environment.
        /// Caution: DO NOT call this method a second time inside the action, it will cause a deadlock.
        /// </summary>
        /// <param name="action">The action that is to be executed.</param>
        void ExecuteThreadSafe(Action action);

        /// <summary>
        /// Executes the function in a thread-safe environment.
        /// Caution: DO NOT call this method a second time inside the action, it will cause a deadlock.
        /// </summary>
        /// <param name="func">The function that is to be executed.</param>
        /// <returns>Returns the result of the function.</returns>
        TReturn ExecuteThreadSafe<TReturn>(Func<TReturn> func);

        /// <summary>
        /// Executes the initalize action in a thread-safe environment and sets the
        /// <see cref="StateVariablesInitialized"/> flag to true.
        /// </summary>
        /// <param name="action">The action that initializes the state variable.</param>
        void Init(Action action);
    }
}
