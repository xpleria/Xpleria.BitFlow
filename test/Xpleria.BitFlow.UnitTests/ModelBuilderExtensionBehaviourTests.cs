// -------------------------------------------------------------------------------
// <copyright file="ModelBuilderExtensionBehaviourTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xpleria.BitFlow.EFCore;
using Xunit;

/// <summary>The model-builder extensions: DateTime kind normalisation, enum-to-string mapping and the soft-delete filter.</summary>
public sealed class ModelBuilderExtensionBehaviourTests
{
    [Fact]
    public void SetDateTimeKind_ConverterMarksLoadedValuesWithTheRequestedKind()
    {
        using var context = new ShapeContext();

        var converter = context.Model.FindEntityType(typeof(ShapeEntity))!
            .FindProperty(nameof(ShapeEntity.Created))!
            .GetValueConverter();
        converter.ShouldNotBeNull();
        var loaded = (DateTime)converter.ConvertFromProvider(new DateTime(2024, 1, 1, 8, 0, 0, DateTimeKind.Unspecified))!;

        loaded.Kind.ShouldBe(DateTimeKind.Local);
    }

    [Fact]
    public void SetDateTimeKind_AppliesToEveryDateTimeProperty()
    {
        using var context = new ShapeContext();

        var lastUpdated = context.Model.FindEntityType(typeof(ShapeEntity))!.FindProperty(nameof(ShapeEntity.LastUpdated))!;

        lastUpdated.GetValueConverter().ShouldNotBeNull();
    }

    [Fact]
    public void SetDateTimeKind_NullModelBuilder_DoesNothing()
    {
        ModelBuilder builder = null;

        Should.NotThrow(() => builder.SetDateTimeKind(DateTimeKind.Utc));
    }

    [Fact]
    public void SetEnumStringConverter_MapsEnumAndNullableEnumToString()
    {
        using var context = new ShapeContext();
        var entityType = context.Model.FindEntityType(typeof(ShapeEntity))!;

        entityType.FindProperty(nameof(ShapeEntity.Status))!.GetProviderClrType().ShouldBe(typeof(string));
        entityType.FindProperty(nameof(ShapeEntity.OptionalStatus))!.GetProviderClrType().ShouldBe(typeof(string));
    }

    [Fact]
    public void SetEnumStringConverter_NullModelBuilder_DoesNothing()
    {
        ModelBuilder builder = null;

        Should.NotThrow(() => builder.SetEnumStringConverter());
    }

    [Fact]
    public async Task ApplySoftDeleteQueryFilter_HidesDeletedRowsUnlessIgnored()
    {
        using var context = new SoftDeleteContext();
        context.Entities.Add(new SoftEntity { Name = "live" });
        context.Entities.Add(new SoftEntity { Name = "gone", IsDeleted = true });
        await context.SaveChangesAsync();

        (await context.Entities.CountAsync()).ShouldBe(1);
        (await context.Entities.IgnoreQueryFilters().CountAsync()).ShouldBe(2);
    }

    [Fact]
    public void ApplySoftDeleteQueryFilter_NullModelBuilder_DoesNothing()
    {
        ModelBuilder builder = null;

        Should.NotThrow(() => builder.ApplySoftDeleteQueryFilter());
    }
}

/// <summary>A model that exercises the DateTime and enum conversions.</summary>
internal sealed class ShapeEntity : Entity
{
    public DateTime Created { get; set; }

    public TestEnum Status { get; set; }

    public TestEnum? OptionalStatus { get; set; }
}

/// <summary>A context that applies <see cref="ModelBuilderExtension.SetDateTimeKind"/> and the enum converter.</summary>
internal sealed class ShapeContext : DbContext
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.UseInMemoryDatabase("shape-" + Guid.NewGuid().ToString("N"));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ShapeEntity>();
        modelBuilder.SetDateTimeKind(DateTimeKind.Local);
        modelBuilder.SetEnumStringConverter();
    }
}

/// <summary>An <see cref="IEntity"/> whose rows are hidden by the soft-delete filter.</summary>
internal sealed class SoftEntity : Entity
{
    public string Name { get; set; } = string.Empty;
}

/// <summary>A context that applies the soft-delete query filter.</summary>
internal sealed class SoftDeleteContext : DbContext
{
    public DbSet<SoftEntity> Entities => this.Set<SoftEntity>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.UseInMemoryDatabase("soft-" + Guid.NewGuid().ToString("N"));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SoftEntity>();
        modelBuilder.ApplySoftDeleteQueryFilter();
    }
}
