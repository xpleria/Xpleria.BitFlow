// -------------------------------------------------------------------------------
// <copyright file="EntityBaseClassTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using System;
using Shouldly;
using Xpleria.BitFlow.EFCore;
using Xunit;

/// <summary>The base entity classes: identity, soft-delete flag and the UTC normalisation of <c>LastUpdated</c>.</summary>
public sealed class EntityBaseClassTests
{
    [Fact]
    public void Entity_New_GetsANonEmptyId()
    {
        var entity = new GuidEntity();

        entity.Id.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public void Entity_SetIdToEmpty_IsIgnored()
    {
        var entity = new GuidEntity();
        var original = entity.Id;

        entity.Id = Guid.Empty;

        entity.Id.ShouldBe(original);
    }

    [Fact]
    public void Entity_SetIdToValue_StoresIt()
    {
        var entity = new GuidEntity();
        var id = Guid.NewGuid();

        entity.Id = id;

        entity.Id.ShouldBe(id);
    }

    [Fact]
    public void Entity_IsDeleted_DefaultsToFalseAndCanBeSet()
    {
        var entity = new GuidEntity();
        entity.IsDeleted.ShouldBeFalse();

        entity.IsDeleted = true;

        entity.IsDeleted.ShouldBeTrue();
    }

    [Fact]
    public void Entity_LastUpdated_DefaultsToTheCurrentUtcTime()
    {
        var before = DateTime.UtcNow;

        var entity = new GuidEntity();

        entity.LastUpdated.Kind.ShouldBe(DateTimeKind.Utc);
        entity.LastUpdated.ShouldBeGreaterThanOrEqualTo(before);
    }

    [Fact]
    public void Entity_LastUpdatedSetToMinValue_ResetsToTheCurrentUtcTime()
    {
        var entity = new GuidEntity { LastUpdated = new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc) };
        var before = DateTime.UtcNow;

        entity.LastUpdated = DateTime.MinValue;

        entity.LastUpdated.ShouldBeGreaterThanOrEqualTo(before);
    }

    [Fact]
    public void Entity_LastUpdatedSetToLocalTime_IsStoredAsUtc()
    {
        var local = new DateTime(2024, 6, 1, 12, 30, 0, DateTimeKind.Local);
        var entity = new GuidEntity();

        entity.LastUpdated = local;

        entity.LastUpdated.Kind.ShouldBe(DateTimeKind.Utc);
        entity.LastUpdated.ShouldBe(local.ToUniversalTime());
    }

    [Fact]
    public void GenericEntity_Constructor_SetsTheId()
    {
        var entity = new IntEntity(7);

        entity.Id.ShouldBe(7);
        entity.IsDeleted.ShouldBeFalse();
    }

    [Fact]
    public void GenericEntity_LastUpdatedSetToLocalTime_IsStoredAsUtc()
    {
        var local = new DateTime(2024, 6, 1, 12, 30, 0, DateTimeKind.Local);
        var entity = new IntEntity(1) { LastUpdated = local };

        entity.LastUpdated.Kind.ShouldBe(DateTimeKind.Utc);
        entity.LastUpdated.ShouldBe(local.ToUniversalTime());
    }
}

/// <summary>A concrete <see cref="Entity"/> with the default GUID key.</summary>
internal sealed class GuidEntity : Entity
{
}

/// <summary>A concrete <see cref="Entity{TKey}"/> with an integer key.</summary>
internal sealed class IntEntity : Entity<int>
{
    public IntEntity(int id)
        : base(id)
    {
    }
}
