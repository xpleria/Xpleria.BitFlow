// -------------------------------------------------------------------------------
// <copyright file="GenericParameterDefinitions.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.SourceGenerators;

using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

/// <summary>
/// Defines the generic parameters understood by the BitFlow generic
/// arity generator.
/// </summary>
internal static class GenericParameterDefinitions
{
    private static readonly IReadOnlyDictionary<string, string?> Defaults =
        new Dictionary<string, string?>
        {
            ["TKey"] = null,
            ["TDataType"] = null,
            ["TEntity"] = null,
            ["TTable"] = "global::Xpleria.BitFlow.EFCore.IEntityTable<TKey, TEntity>",
            ["TReceiver"] = "global::Xpleria.BitFlow.Receivers.IDataReceiver<TDataType>",
            ["TDataStore"] = "global::Xpleria.BitFlow.Stores.IDataStore<TKey, TDataType>",
            ["TStateProvider"] = "global::Xpleria.BitFlow.StateProviders.IStateProvider<TDataType>",
        };

    /// <summary>
    /// Determines whether all generic parameters are supported by the generic arity generator.
    /// </summary>
    /// <param name="parameters">
    /// The generic type parameters to validate.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if all parameters are supported, appear in the expected order,
    /// and the type begins with <c>TKey</c> and <c>TDataType</c>; otherwise, <see langword="false"/>.
    /// </returns>
    public static bool IsSupported(ImmutableArray<ITypeParameterSymbol> parameters)
    {
        var previousIndex = -1;

        foreach (var parameter in parameters)
        {
            if (!Defaults.ContainsKey(parameter.Name))
            {
                return false;
            }

            var index = GetIndex(parameter.Name);

            if (index <= previousIndex)
            {
                return false;
            }

            previousIndex = index;
        }

        return parameters.Length >= 2 && parameters[0].Name == "TKey" && parameters[1].Name == "TDataType";
    }

    /// <summary>
    /// Gets the first arity at which the generator may omit trailing generic parameters.
    /// </summary>
    /// <param name="parameters">The generic parameters for the canonical type.</param>
    /// <returns>The minimum arity that still preserves all required parameters.</returns>
    public static int GetMinimumGenerationArity(ImmutableArray<ITypeParameterSymbol> parameters)
    {
        for (var i = 0; i < parameters.Length; i++)
        {
            var name = parameters[i].Name;
            if (name is "TTable" or "TReceiver" or "TDataStore" or "TStateProvider")
            {
                return i;
            }
        }

        return parameters.Length;
    }

    /// <summary>
    /// Gets the default type used when the specified generic parameter is omitted.
    /// </summary>
    /// <param name="parameter">The generic parameter being resolved.</param>
    /// <param name="table">Optional override for the table default type.</param>
    /// <param name="receiver">Optional override for the receiver default type.</param>
    /// <param name="dataStore">Optional override for the data store default type.</param>
    /// <param name="stateProvider">Optional override for the state provider default type.</param>
    /// <returns>The fully qualified default type associated with the specified generic parameter.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when no default type is defined for the specified parameter, or when the
    /// parameter is not permitted to be omitted.
    /// </exception>
    public static string GetDefaultType(
        ITypeParameterSymbol parameter,
        string? table = null,
        string? receiver = null,
        string? dataStore = null,
        string? stateProvider = null)
    {
        if (parameter.Name == "TTable" && table is not null)
        {
            return table;
        }

        if (parameter.Name == "TReceiver" && receiver is not null)
        {
            return receiver;
        }

        if (parameter.Name == "TDataStore" && dataStore is not null)
        {
            return dataStore;
        }

        if (parameter.Name == "TStateProvider" && stateProvider is not null)
        {
            return stateProvider;
        }

        if (!Defaults.TryGetValue(parameter.Name, out var value))
        {
            throw new InvalidOperationException($"No default type is defined for generic parameter '{parameter.Name}'.");
        }

        return value ?? throw new InvalidOperationException($"Generic parameter '{parameter.Name}' cannot be omitted.");
    }

    private static int GetIndex(string name)
    {
        return name switch
        {
            "TKey" => 0,
            "TDataType" => 1,
            "TEntity" => 2,
            "TTable" => 3,
            "TReceiver" => 4,
            "TDataStore" => 5,
            "TStateProvider" => 6,
            _ => -1,
        };
    }
}

