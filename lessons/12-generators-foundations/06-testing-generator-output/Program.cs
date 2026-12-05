using System;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Testing generator output: text plus a checksum");

var (compilation, _) = CompilationFactory.CreateWithTree(
    "public sealed class OrderSnapshot { public decimal Total { get; set; } }",
    "SnapshotOutputDemo");
var driver = CSharpGeneratorDriver.Create(new SnapshotSummaryGenerator().AsSourceGenerator());
var generated = driver.RunGenerators(compilation)
    .GetRunResult()
    .Results
    .Single()
    .GeneratedSources
    .Single();

var actualText = Normalize(generated.SourceText.ToString());
string[] expectedLines =
[
    "namespace Generated",
    "{",
    "    public static class OrderSnapshotSummary",
    "    {",
    "        public const string Value = \"OrderSnapshot\";",
    "    }",
    "}",
];
var expectedText = string.Join("\n", expectedLines);
var expected = SourceText.From(expectedText, Encoding.UTF8, SourceHashAlgorithm.Sha256);

LessonConsole.Section("The generated file");
LessonConsole.Result("hint", generated.HintName);
LessonConsole.Result("text matches expectation", actualText == expectedText);
LessonConsole.Result("checksum algorithm", generated.SourceText.ChecksumAlgorithm);
LessonConsole.Result(
    "sha256 prefix",
    Convert.ToHexString([.. generated.SourceText.GetChecksum().Take(8)]));

LessonConsole.Section("The recorded expectation");
LessonConsole.Result("checksum algorithm", expected.ChecksumAlgorithm);
LessonConsole.Result("checksums equal", ChecksumsEqual(generated.SourceText, expected));

var sha1 = SourceText.From(expectedText, Encoding.UTF8, SourceHashAlgorithm.Sha1);
LessonConsole.Result(
    "same text under Sha1",
    ChecksumsEqual(expected, sha1) ? "same checksum" : "different checksum");

var staleText = expectedText.Replace("OrderSnapshot", "OrderSnapshotDraft");
var stale = SourceText.From(staleText, Encoding.UTF8, SourceHashAlgorithm.Sha256);
LessonConsole.Result("stale text matches", actualText == staleText);
LessonConsole.Result("stale checksum matches", ChecksumsEqual(generated.SourceText, stale));
LessonConsole.Note("The checksum algorithm is part of the expectation; identical text is not the same generated file under a different algorithm.");
LessonConsole.Note("Record the hint name, the exact text and the algorithm, then fail when any of them changes.");

static bool ChecksumsEqual(SourceText left, SourceText right) =>
    left.GetChecksum().SequenceEqual(right.GetChecksum());

static string Normalize(string text) => text.Replace("\r\n", "\n");

[Generator]
public sealed class SnapshotSummaryGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var names = context.SyntaxProvider.CreateSyntaxProvider(
            predicate: static (node, _) =>
                node is ClassDeclarationSyntax declaration &&
                declaration.Identifier.Text.EndsWith("Snapshot", StringComparison.Ordinal),
            transform: static (context, _) =>
                ((ClassDeclarationSyntax)context.Node).Identifier.Text);

        context.RegisterSourceOutput(names, static (production, name) =>
        {
            var source = string.Join("\n", new[]
            {
                "namespace Generated",
                "{",
                "    public static class " + name + "Summary",
                "    {",
                "        public const string Value = \"" + name + "\";",
                "    }",
                "}",
            });

            production.AddSource(name + ".Summary.g.cs", source);
        });
    }
}
