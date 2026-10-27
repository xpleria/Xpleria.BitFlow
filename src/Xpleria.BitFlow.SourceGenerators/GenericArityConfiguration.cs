// -------------------------------------------------------------------------------
// <copyright file="GenericArityConfiguration.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.SourceGenerators;

internal sealed record GenericArityConfiguration(
    string? TableDefault = null,
    string? ReceiverDefault = null,
    string? DataStoreDefault = null,
    string? StateProviderDefault = null);

