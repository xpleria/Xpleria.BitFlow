// -------------------------------------------------------------------------------
// <copyright file="GenericArityConfiguration.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.SourceGenerators;

internal sealed record GenericArityConfiguration(
    string? TableDefault = null,
    string? ReceiverDefault = null,
    string? DataStoreDefault = null,
    string? StateProviderDefault = null);

