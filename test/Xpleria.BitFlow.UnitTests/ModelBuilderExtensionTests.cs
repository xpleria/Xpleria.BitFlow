// -------------------------------------------------------------------------------
// <copyright file="ModelBuilderExtensionTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using System.Linq;
using Shouldly;
using Xunit;

public class ModelBuilderExtensionTests
{
    [Fact]
    public void ModelBuilderExtension_ConvertsDateTimes_AndEnums()
    {
        using var context = new TestDbContext();
        var entityType = context.Model.FindEntityType(typeof(TestDbEntity));
        entityType.ShouldNotBeNull();

        var dateTimeProperty = entityType.GetProperties().Single(p => p.Name == nameof(TestDbEntity.UpdatedAt));
        var enumProperty = entityType.GetProperties().Single(p => p.Name == nameof(TestDbEntity.Status));

        dateTimeProperty.GetValueConverter().ShouldNotBeNull();
        enumProperty.GetProviderClrType().ShouldBe(typeof(string));
    }
}
