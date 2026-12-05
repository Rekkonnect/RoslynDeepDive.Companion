using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Generator diagnostics: a configuration contract");

//lang=C#
var source = """
public sealed class RetryConfig
{
    public int Attempts { get; set; } = 3;
}

public sealed class TimeoutConfig
{
    public TimeoutConfig(int seconds)
    {
        Seconds = seconds;
    }

    public int Seconds { get; }
}

public sealed class PlainSettings
{
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "ConfigDiagnosticsDemo");
var driver = CSharpGeneratorDriver.Create(new ConfigInfoGenerator().AsSourceGenerator());
var runResult = driver.RunGenerators(compilation).GetRunResult().Results.Single();

LessonConsole.Section("Generated metadata");
foreach (var generated in runResult.GeneratedSources)
{
    var schema = CSharpSyntaxTree.ParseText(generated.SourceText.ToString())
        .GetRoot()
        .DescendantNodes()
        .OfType<LiteralExpressionSyntax>()
        .Single()
        .Token
        .ValueText;
    LessonConsole.Result(generated.HintName, schema);
}

LessonConsole.Section("Contract diagnostics");
foreach (var diagnostic in runResult.Diagnostics)
{
    LessonConsole.Bullet(Display.Diagnostic(diagnostic));
}

LessonConsole.Section("What the generator accepted");
LessonConsole.Result(
    "classes ending in Config",
    tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>()
        .Count(declaration => declaration.Identifier.Text.EndsWith("Config", StringComparison.Ordinal)));
LessonConsole.Result("generated sources", runResult.GeneratedSources.Length);
LessonConsole.Result("diagnostics", runResult.Diagnostics.Length);
LessonConsole.Note("RetryConfig gets the implicit public parameterless constructor the C# compiler adds.");
LessonConsole.Note("TimeoutConfig only exposes one that takes an int, so the generator cannot build its metadata.");
LessonConsole.Note("PlainSettings is ignored because its name does not match the generator's contract.");

[Generator]
public sealed class ConfigInfoGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor MissingConstructor = new(
        id: "CFG001",
        title: "Config type needs a parameterless constructor",
        messageFormat: "Configuration type '{0}' must expose a public parameterless constructor",
        category: "Configuration",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var configs = context.SyntaxProvider.CreateSyntaxProvider(
            predicate: static (node, _) =>
                node is ClassDeclarationSyntax declaration &&
                declaration.Identifier.Text.EndsWith("Config", StringComparison.Ordinal),
            transform: static (context, cancellationToken) =>
            {
                var declaration = (ClassDeclarationSyntax)context.Node;
                var symbol = context.SemanticModel.GetDeclaredSymbol(declaration, cancellationToken);
                if (symbol is not INamedTypeSymbol config)
                {
                    return null;
                }

                var hasParameterlessConstructor = config.InstanceConstructors.Any(constructor =>
                    constructor.Parameters.Length == 0 &&
                    constructor.DeclaredAccessibility == Accessibility.Public);

                return new ConfigModel(
                    config.Name,
                    hasParameterlessConstructor,
                    declaration.Identifier.GetLocation());
            });

        context.RegisterSourceOutput(configs, static (production, config) =>
        {
            if (config is null)
            {
                return;
            }

            if (!config.HasParameterlessConstructor)
            {
                production.ReportDiagnostic(Diagnostic.Create(
                    MissingConstructor,
                    config.Location,
                    config.Name));
                return;
            }

            var source =
                "namespace Generated\n" +
                "{\n" +
                "    public static class " + config.Name + "Info\n" +
                "    {\n" +
                "        public const string Schema = \"" + config.Name + "\";\n" +
                "    }\n" +
                "}";

            production.AddSource(config.Name + ".Info.g.cs", source);
        });
    }
}

public sealed record ConfigModel(string Name, bool HasParameterlessConstructor, Location Location);
