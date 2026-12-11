// -------------------------------------------------------------------------------
// <copyright file="ModelBuilderExtension.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore;

using System;
using System.Linq;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

/// <summary>
/// A class containing extension methods for entities.
/// </summary>
public static class ModelBuilderExtension
{
    /// <summary>
    /// Sets the <see cref="DateTimeKind"/> of all the <see cref="DateTime"/> and
    /// <see cref="DateTime"/><see langword="?"/> properties of all entities.
    /// </summary>
    /// <param name="modelBuilder">The builder being used to construct the model for this context.</param>
    /// <param name="dateTimeKind">One of the enumeration values that indicates whether the new
    /// object represents local time, UTC, or neither.</param>
    public static void SetDateTimeKind(this ModelBuilder modelBuilder, DateTimeKind dateTimeKind)
    {
        var dateTimeConverter = new ValueConverter<DateTime, DateTime>(v => v, v => DateTime.SpecifyKind(v, dateTimeKind));

        var properties = modelBuilder?.Model.GetEntityTypes()
            .SelectMany(e => e.GetProperties())
            .Where(p => p.ClrType == typeof(DateTime) || p.ClrType == typeof(DateTime?));

        if (properties is null)
        {
            return;
        }

        foreach (var property in properties)
        {
            property.SetValueConverter(dateTimeConverter);
        }
    }

    /// <summary>
    /// Sets the Enum -> String value converter for all enum properties of all entities.
    /// </summary>
    /// <param name="modelBuilder">The builder being used to construct the model for this context.</param>
    public static void SetEnumStringConverter(this ModelBuilder modelBuilder)
    {
        var properties = modelBuilder?.Model.GetEntityTypes()
            .SelectMany(e => e.GetProperties())
            .Where(p => (Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType).IsEnum);

        if (properties is null)
        {
            return;
        }

        foreach (var property in properties)
        {
            property.SetProviderClrType(typeof(string));
        }
    }

    /// <summary>
    /// Applies a global query filter for soft delete to all entities implementing <see cref="IEntity"/>.
    /// This filters out deleted entities (where IsDeleted == true) from all queries automatically.
    /// </summary>
    /// <param name="modelBuilder">The builder being used to construct the model for this context.</param>
    public static void ApplySoftDeleteQueryFilter(this ModelBuilder modelBuilder)
    {
        if (modelBuilder is null)
        {
            return;
        }

        var entityTypes = modelBuilder.Model.GetEntityTypes()
            .Where(t => typeof(IEntity).IsAssignableFrom(t.ClrType));

        foreach (var entityType in entityTypes)
        {
            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var property = Expression.Property(parameter, nameof(IEntity.IsDeleted));
            var body = Expression.Not(property);
            var lambda = Expression.Lambda(body, parameter);

            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
        }
    }
}

