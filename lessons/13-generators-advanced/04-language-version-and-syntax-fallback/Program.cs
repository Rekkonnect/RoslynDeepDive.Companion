using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Language version and syntax fallback: snapshots for four projects");

var source = "public sealed class CartState { }";
var cases = new (string Label, LanguageVersion Version)[]
{
    ("C# 7.0", LanguageVersion.CSharp7),
    ("C# 7.3", LanguageVersion.CSharp7_3),
    ("C# 10.0", LanguageVersion.CSharp10),
    ("C# 15.0", LanguageVersion.CSharp15),
};

foreach (var (label, version) in cases)
{
    RunCase(source, label, version);
}

LessonConsole.Note("The generator reads ParseOptionsProvider and emits syntax the target version can parse.");
LessonConsole.Note("Under C# 7.0 there is no equivalent shape, so the generator reports GEN1002 instead of emitting broken code.");

static void RunCase(string source, string label, LanguageVersion version)
{
    var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(version);
    var tree = CompilationFactory.Parse(source, parseOptions);
    var compilation = CompilationFactory.Create([tree], "SnapshotFallbackDemo");
    var driver = CSharpGeneratorDriver.Create(
        generators: [new SnapshotFallbackGenerator().AsSourceGenerator()],
        parseOptions: parseOptions);
    var result = driver.RunGenerators(compilation).GetRunResult().Results.Single();

    LessonConsole.Section(label);
    if (result.Diagnostics.Length > 0)
    {
        foreach (var diagnostic in result.Diagnostics)
        {
            LessonConsole.Result("diagnostic", Display.Diagnostic(diagnostic));
        }
    }
    else
    {
        foreach (var generated in result.GeneratedSources)
        {
            LessonConsole.Result("generated", generated.HintName + " (" + Classify(generated) + ")");
        }
    }
}

static string Classify(GeneratedSourceResult generated)
{
    var root = CSharpSyntaxTree.ParseText(generated.SourceText.ToString()).GetRoot();
    var declaration = root.DescendantNodes()
        .First(node => node is RecordDeclarationSyntax or StructDeclarationSyntax);
    return declaration switch
    {
        RecordDeclarationSyntax record when record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) => "record struct",
        StructDeclarationSyntax => "struct",
        _ => declaration.Kind().ToString(),
    };
}

[Generator]
public sealed class SnapshotFallbackGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor UnsupportedLanguageVersion = new(
        id: "GEN1002",
        title: "Language version cannot express the snapshot",
        messageFormat: "The selected language version cannot express the generated snapshot type",
        category: "SourceGeneration",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var names = context.SyntaxProvider.CreateSyntaxProvider(
            predicate: static (node, _) => node is ClassDeclarationSyntax,
            transform: static (context, _) =>
                ((ClassDeclarationSyntax)context.Node).Identifier.Text);

        var namesAndOptions = names.Combine(context.ParseOptionsProvider);

        context.RegisterSourceOutput(namesAndOptions, static (production, item) =>
        {
            var (name, options) = item;
            var version = options is CSharpParseOptions csharp
                ? csharp.LanguageVersion
                : LanguageVersion.Default;

            string source;
            if (version >= LanguageVersion.CSharp10)
            {
                source =
                    "namespace Generated\n" +
                    "{\n" +
                    "    public readonly record struct " + name + "Snapshot(string Name);\n" +
                    "}";
            }
            else if (version >= LanguageVersion.CSharp7_3)
            {
                source =
                    "namespace Generated\n" +
                    "{\n" +
                    "    public readonly struct " + name + "Snapshot\n" +
                    "    {\n" +
                    "        public " + name + "Snapshot(string name)\n" +
                    "        {\n" +
                    "            Name = name;\n" +
                    "        }\n" +
                    "\n" +
                    "        public string Name { get; }\n" +
                    "    }\n" +
                    "}";
            }
            else
            {
                production.ReportDiagnostic(Diagnostic.Create(UnsupportedLanguageVersion, Location.None));
                return;
            }

            production.AddSource(name + ".Snapshot.g.cs", source);
        });
    }
}
