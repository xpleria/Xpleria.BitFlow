// -------------------------------------------------------------------------------
// <copyright file="GenerateGenericArityAttribute.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.SourceGeneration;

using System;

/// <summary>
/// This attribute is used to specify the configuration for generating generic arity.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class GenerateGenericArityAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GenerateGenericArityAttribute"/> class.
    /// </summary>
    /// <param name="table">The table configuration for the generic arity generation.</param>
    /// <param name="receiver">The receiver configuration for the generic arity generation.</param>
    /// <param name="dataStore">The data store configuration for the generic arity generation.</param>
    /// <param name="stateProvider">The state provider configuration for the generic arity generation.</param>
    public GenerateGenericArityAttribute(string? table = null, string? receiver = null, string? dataStore = null, string? stateProvider = null)
    {
        this.Table = table;
        this.Receiver = receiver;
        this.DataStore = dataStore;
        this.StateProvider = stateProvider;
    }

    /// <summary>
    /// Gets the receiver configuration for the generic arity generation.
    /// </summary>
    public string? Receiver { get; }

    /// <summary>
    /// Gets the data store configuration for the generic arity generation.
    /// </summary>
    public string? DataStore { get; }

    /// <summary>
    /// Gets the state provider configuration for the generic arity generation.
    /// </summary>
    public string? StateProvider { get; }

    /// <summary>
    /// Gets the table configuration for the generic arity generation.
    /// </summary>
    public string? Table { get; }
}
