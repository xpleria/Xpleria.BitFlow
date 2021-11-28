// -------------------------------------------------------------------------------
// <copyright file="ModelBuilderExtension.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.EFCore
{
    using System;
    using System.Linq;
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
    }
}
