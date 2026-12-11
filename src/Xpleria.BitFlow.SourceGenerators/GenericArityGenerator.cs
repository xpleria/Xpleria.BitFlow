// -------------------------------------------------------------------------------
// <copyright file="GenericArityGenerator.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.SourceGenerators;

using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Generates lower-arity generic wrappers for marked generic types.
/// </summary>
[Generator]
public sealed class GenericArityGenerator : IIncrementalGenerator
{
    private const string AttributeMetadataName =
        "Xpleria.BitFlow.SourceGeneration.GenerateGenericArityAttribute";

    /// <summary>
    /// Initializes the source generator.
    /// </summary>
    /// <param name="context">The incremental generation context.</param>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var classes = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                AttributeMetadataName,
                static (node, _) => node is ClassDeclarationSyntax,
                static (ctx, _) => (INamedTypeSymbol)ctx.TargetSymbol);

        context.RegisterSourceOutput(
            classes,
            static (sourceProductionContext, symbol) =>
                Generate(sourceProductionContext, symbol));
    }

    private static void Generate(
        SourceProductionContext context,
        INamedTypeSymbol canonicalType)
    {
        var parameters = canonicalType.TypeParameters;

        if (parameters.Length < 3)
        {
            return;
        }

        if (!GenericParameterDefinitions.IsSupported(parameters))
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    Diagnostics.UnsupportedGenericParameter,
                    canonicalType.Locations.FirstOrDefault(),
                    canonicalType.Name));

            return;
        }

        var configuration = GetConfiguration(canonicalType);
        var minimumArity = GenericParameterDefinitions.GetMinimumGenerationArity(parameters);

        for (var arity = minimumArity; arity < parameters.Length; arity++)
        {
            WrapperGenerator.Generate(
                context,
                canonicalType,
                arity,
                configuration);
        }
    }

    private static GenericArityConfiguration GetConfiguration(INamedTypeSymbol canonicalType)
    {
        foreach (var attribute in canonicalType.GetAttributes())
        {
            if (attribute.AttributeClass is null ||
                attribute.AttributeClass.ToDisplayString() != AttributeMetadataName)
            {
                continue;
            }

            return new GenericArityConfiguration(
                attribute.ConstructorArguments.Length > 0 ? attribute.ConstructorArguments[0].Value as string : null,
                attribute.ConstructorArguments.Length > 1 ? attribute.ConstructorArguments[1].Value as string : null,
                attribute.ConstructorArguments.Length > 2 ? attribute.ConstructorArguments[2].Value as string : null,
                attribute.ConstructorArguments.Length > 3 ? attribute.ConstructorArguments[3].Value as string : null);
        }

        return new GenericArityConfiguration();
    }
}

