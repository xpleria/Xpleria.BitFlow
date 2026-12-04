// -------------------------------------------------------------------------------
// <copyright file="QueryOptions`1.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore.Config;

using System;
using System.Linq;

/// <summary>Options used to compose an entity-table query.</summary>
/// <typeparam name="TEntity">The entity type.</typeparam>
/// <param name="Count">The maximum number of entities to return; <c>0</c> or less means no limit.</param>
/// <param name="LastUpdated">When set, only entities updated after this instant are returned.</param>
/// <param name="Predicate">An optional filter applied to each entity.</param>
/// <param name="OrderBy">An optional ordering applied before <paramref name="Count"/>.</param>
/// <param name="IncludeRelatedEntities">Whether related entities are loaded with each result.</param>
public sealed record QueryOptions<TEntity>(
    int Count = 0,
    DateTime? LastUpdated = null,
    Func<TEntity, bool>? Predicate = null,
    Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? OrderBy = null,
    bool IncludeRelatedEntities = false);
