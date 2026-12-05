using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Basic.Reference.Assemblies;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace RoslynDeepDive.Companion.Roslyn;

/// <summary>
/// Builds small, real compilations for the labs. Every example uses the .NET 11
/// reference set, the same baseline as the course exercises.
/// </summary>
public static class CompilationFactory
{
    public static CSharpParseOptions ParseOptions { get; } =
        CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp15);

    public static SyntaxTree Parse(
        [StringSyntax("C#")] string source,
        CSharpParseOptions? parseOptions = null)
    {
        return CSharpSyntaxTree.ParseText(
            SourceText.From(source),
            parseOptions ?? ParseOptions);
    }

    public static CSharpCompilation Create(
        [StringSyntax("C#")] string source,
        string assemblyName = "CompanionDemo",
        IEnumerable<MetadataReference>? additionalReferences = null,
        CSharpParseOptions? parseOptions = null)
    {
        return Create(
            [Parse(source, parseOptions)],
            assemblyName,
            additionalReferences);
    }

    public static (CSharpCompilation Compilation, SyntaxTree Tree) CreateWithTree(
        [StringSyntax("C#")] string source,
        string assemblyName = "CompanionDemo",
        IEnumerable<MetadataReference>? additionalReferences = null,
        CSharpParseOptions? parseOptions = null)
    {
        var tree = Parse(source, parseOptions);
        var compilation = Create([tree], assemblyName, additionalReferences);
        return (compilation, tree);
    }

    public static CSharpCompilation Create(
        IEnumerable<SyntaxTree> trees,
        string assemblyName = "CompanionDemo",
        IEnumerable<MetadataReference>? additionalReferences = null)
    {
        var references = new List<MetadataReference>(Net110.References.All);
        if (additionalReferences is not null)
        {
            references.AddRange(additionalReferences);
        }

        return CSharpCompilation.Create(
            assemblyName,
            trees,
            references,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));
    }
}
