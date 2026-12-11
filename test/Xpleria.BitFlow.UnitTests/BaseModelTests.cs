// -------------------------------------------------------------------------------
// <copyright file="BaseModelTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1402, SA1518, SA1600, SA1602, SA1633, SA1649

namespace Xpleria.BitFlow.UnitTests;

using System;
using Shouldly;
using Xunit;

public class BaseModelTests
{
    [Fact]
    public void BaseModel_UsesUtcNowByDefault_AndPreservesExplicitTimestamp()
    {
        var before = DateTime.UtcNow;
        var model = new TestBaseModel();
        model.LastUpdated.ShouldBeGreaterThanOrEqualTo(before);

        var expected = new DateTime(2025, 02, 03, 04, 05, 06, DateTimeKind.Utc);
        var timedModel = new TestBaseModel(expected);
        timedModel.LastUpdated.ShouldBe(expected);
    }

    [Fact]
    public void DataModel_And_FileDataModel_AssignIdentityAndFileMetadata()
    {
        var id = 42;
        var model = new TestModel(id);
        model.Id.ShouldBe(id);
        model.LastUpdated.ShouldNotBe(default);

        var fileModel = new TestFileModel(id, "report.json", new DateTime(2025, 05, 01, 12, 00, 00, DateTimeKind.Utc));
        fileModel.Id.ShouldBe(id);
        fileModel.FileName.ShouldBe("report.json");
        fileModel.LastUpdated.ShouldBe(new DateTime(2025, 05, 01, 12, 00, 00, DateTimeKind.Utc));
    }
}
