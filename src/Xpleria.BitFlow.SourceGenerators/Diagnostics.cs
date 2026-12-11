// -------------------------------------------------------------------------------
// <copyright file="Diagnostics.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.SourceGenerators;

using Microsoft.CodeAnalysis;

#pragma warning disable SA1402

internal static class Diagnostics
{
    /// <summary>
    /// Reported when a marked type contains unsupported generic parameters.
    /// </summary>
    public static readonly DiagnosticDescriptor UnsupportedGenericParameter =
        new(
            id: "BF001",
            title: "Unsupported generic parameter",
            messageFormat:
                "Type '{0}' contains a generic parameter that is not one of TKey, TDataType, TReceiver, TDataStore or TStateProvider.",
            category: "BitFlow.SourceGeneration",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);
}

#pragma warning restore SA1402

