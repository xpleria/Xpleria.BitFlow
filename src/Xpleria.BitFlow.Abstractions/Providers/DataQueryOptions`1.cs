// -------------------------------------------------------------------------------
// <copyright file="DataQueryOptions`1.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

using System;
using System.Collections.Generic;

/// <summary>Options for a data-model query on an <see cref="IReadOnlyDataProvider{TKey, TDataType}"/>.</summary>
/// <remarks>
/// These options operate on data models in memory: <paramref name="Predicate"/> first, then
/// <paramref name="Query"/>. Providers backed by a database also offer an entity-level query
/// that runs in the database.
/// </remarks>
/// <typeparam name="TDataType">The data-model type.</typeparam>
/// <param name="Predicate">An optional filter applied to each data model.</param>
/// <param name="Query">An optional query over the whole (filtered) sequence, e.g. ordering or grouping.</param>
public sealed record DataQueryOptions<TDataType>(
    Func<TDataType, bool>? Predicate = null,
    Func<IEnumerable<TDataType>, IEnumerable<TDataType>>? Query = null);
