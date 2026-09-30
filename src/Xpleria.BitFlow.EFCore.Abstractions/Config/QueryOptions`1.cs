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
public sealed record QueryOptions<TEntity>(
    int Count = 0,
    DateTime? LastUpdated = null,
    Func<TEntity, bool>? Predicate = null,
    Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? OrderBy = null,
    bool IncludeRelatedEntities = false);
