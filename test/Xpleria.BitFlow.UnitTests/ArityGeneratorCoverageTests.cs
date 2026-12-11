// -------------------------------------------------------------------------------
// <copyright file="ArityGeneratorCoverageTests.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.UnitTests;

using System;
using System.IO;
using System.Linq;
using Shouldly;
using Xpleria.BitFlow.SourceGeneration;
using Xunit;

/// <summary>
/// Verifies the source-generated arity wrappers exposed by the BitFlow provider families.
/// </summary>
public class ArityGeneratorCoverageTests
{
    private static readonly string[] Expected = ["table", "receiver", "dataStore", "stateProvider"];

    /// <summary>
    /// Ensures the attribute uses the canonical parameter ordering expected by the generator.
    /// </summary>
    [Fact]
    public void GenerateGenericArityAttribute_UsesCanonicalParameterOrder()
    {
        // Arrange
        var constructor = typeof(GenerateGenericArityAttribute).GetConstructors().Single();

        // Act
        var parameterNames = constructor.GetParameters().Select(p => p.Name).ToArray();

        // Assert
        parameterNames.ShouldBe(Expected);
    }

    /// <summary>
    /// Confirms that each generator-backed provider family emits at least one lower-arity wrapper for every supported target framework.
    /// </summary>
    [Fact]
    public void AllGeneratorBackedProviderFamiliesHaveExpectedGeneratedArityWrappers()
    {
        // Arrange
        var repoRoot = GetRepoRoot();

        // Act
        var generatedFiles = Directory.EnumerateFiles(repoRoot, "*.g.cs", SearchOption.AllDirectories)
            .Where(path => path.Contains("GeneratedFiles", StringComparison.OrdinalIgnoreCase))
            .Where(path => path.Contains("GenericArityGenerator", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        var expectedFamilies = new[]
        {
            "DataProvider",
            "ReadOnlyDataProvider",
            "MemoryDataProvider",
            "MemoryReadOnlyDataProvider",
            "FileDataProvider",
            "GenericMemoryDataProvider",
            "DbProvider",
        };

        // Assert
        generatedFiles.ShouldNotBeEmpty("No generated source files were found under the GeneratedFiles folders.");

        foreach (var expectedFamily in expectedFamilies)
        {
            var matchingFiles = generatedFiles
                .Where(path => Path.GetFileNameWithoutExtension(path).StartsWith(expectedFamily + ".", StringComparison.Ordinal))
                .ToArray();

            matchingFiles.ShouldNotBeEmpty($"Expected at least one generated wrapper for {expectedFamily} across the supported target frameworks.");
        }
    }

    /// <summary>
    /// Confirms the generator fills in the correct defaults for the canonical type ordering.
    /// </summary>
    [Fact]
    public void GeneratedProviderWrappersUseDefaultTypeOrder()
    {
        // Arrange
        var repoRoot = GetRepoRoot();
        var dataProviderFile = Directory.EnumerateFiles(repoRoot, "DataProvider.3.g.cs", SearchOption.AllDirectories)
            .FirstOrDefault(path => path.Contains("GenericArityGenerator", StringComparison.OrdinalIgnoreCase));
        var dbProviderFile = Directory.EnumerateFiles(repoRoot, "DbProvider.5.g.cs", SearchOption.AllDirectories)
            .FirstOrDefault(path => path.Contains("GenericArityGenerator", StringComparison.OrdinalIgnoreCase));

        // Assert
        dataProviderFile.ShouldNotBeNullOrEmpty("Could not locate the generated DataProvider.3 wrapper for any supported target framework.");
        dbProviderFile.ShouldNotBeNullOrEmpty("Could not locate the generated DbProvider.5 wrapper for any supported target framework.");

        var dataProviderContent = File.ReadAllText(dataProviderFile!);
        var dbProviderContent = File.ReadAllText(dbProviderFile!);

        dataProviderContent.ShouldContain("global::Xpleria.BitFlow.Receivers.IDataReceiver<TDataType>");
        dataProviderContent.ShouldContain("global::Xpleria.BitFlow.StateProviders.IStateProvider<TDataType>");
        dbProviderContent.ShouldContain("DbProvider<TKey, TDataType, TEntity, TTable, TReceiver>(");
        dbProviderContent.ShouldContain("global::Xpleria.BitFlow.EFCore.IEntityTable<TKey, TEntity>");
    }

    private static string GetRepoRoot()
    {
        return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
    }
}