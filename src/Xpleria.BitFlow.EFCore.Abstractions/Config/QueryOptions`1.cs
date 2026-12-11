// -------------------------------------------------------------------------------
// <copyright file="QueryOptions`1.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore.Config;

using System;
using System.Linq;
using System.Linq.Expressions;

/// <summary>Options used to compose an entity-table query.</summary>
/// <remarks>
/// <para>
/// The options compose into one <see cref="IQueryable{T}"/>, in this order: related entities
/// (<paramref name="IncludeRelatedEntities"/>), tracking (<paramref name="AsNoTracking"/>),
/// <paramref name="LastUpdated"/>, <paramref name="Predicate"/>, <paramref name="Query"/>,
/// <paramref name="OrderBy"/>, <paramref name="Skip"/>, <paramref name="Count"/>. Everything up to
/// <paramref name="Count"/> runs in the database as far as EF Core can translate it.
/// </para>
/// <para>
/// When neither <paramref name="OrderBy"/> nor <paramref name="Query"/> is given, entity-table reads
/// (<c>GetAllAsync</c>) order by <c>LastUpdated</c> descending (newest first).
/// </para>
/// <para>
/// Single-entity and write members read only the properties they document (for example
/// <c>GetOneAsync</c> reads <paramref name="IncludeRelatedEntities"/> and <paramref name="AsNoTracking"/>).
/// </para>
/// </remarks>
/// <typeparam name="TEntity">The entity type.</typeparam>
/// <param name="Count">The maximum number of entities to return; <c>0</c> or less means no limit.</param>
/// <param name="LastUpdated">When set, only entities updated after this instant (compared in UTC) are returned.</param>
/// <param name="Predicate">An optional filter, translated to SQL by EF Core.</param>
/// <param name="OrderBy">An optional ordering applied before <paramref name="Skip"/> and <paramref name="Count"/>.</param>
/// <param name="IncludeRelatedEntities">Whether related entities are loaded with each result (the table's <c>Include</c> override).</param>
/// <param name="Skip">The number of entities to skip before <paramref name="Count"/> is applied; for paging.</param>
/// <param name="AsNoTracking">Whether results are read without change tracking. Defaults to <see langword="false"/>, so entities read and then modified are still saved.</param>
/// <param name="Query">An optional free-form query composition applied after <paramref name="Predicate"/>.</param>
public sealed record QueryOptions<TEntity>(
    int Count = 0,
    DateTime? LastUpdated = null,
    Expression<Func<TEntity, bool>>? Predicate = null,
    Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? OrderBy = null,
    bool IncludeRelatedEntities = false,
    int Skip = 0,
    bool AsNoTracking = false,
    Func<IQueryable<TEntity>, IQueryable<TEntity>>? Query = null);
