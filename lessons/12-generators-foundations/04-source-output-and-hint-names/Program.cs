using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Source output and hint names: an audit manifest");

//lang=C#
var source = """
using Companion.Audit;

[Audited]
public partial class Invoice
{
    public string Number { get; } = "INV-1";
}

[Audited]
public class Receipt
{
    public string Number { get; } = "RCPT-1";
}

public class Draft
{
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "AuditDemo");
var driver = CSharpGeneratorDriver.Create(new AuditManifestGenerator().AsSourceGenerator());
var runResult = driver.RunGenerators(compilation).GetRunResult().Results.Single();

LessonConsole.Section("Post-initialization output");
foreach (var generated in runResult.GeneratedSources.Where(
    item => item.HintName.EndsWith(".g.cs", StringComparison.Ordinal) &&
            !item.HintName.EndsWith(".Audit.g.cs", StringComparison.Ordinal)))
{
    LessonConsole.Result(generated.HintName, "shared marker attribute");
}

LessonConsole.Section("Generated manifests");
foreach (var generated in runResult.GeneratedSources.Where(
    item => item.HintName.EndsWith(".Audit.g.cs", StringComparison.Ordinal)))
{
    var value = CSharpSyntaxTree.ParseText(generated.SourceText.ToString())
        .GetRoot()
        .DescendantNodes()
        .OfType<LiteralExpressionSyntax>()
        .Single()
        .Token
        .ValueText;
    LessonConsole.Result(generated.HintName, value);
}

LessonConsole.Section("Diagnostics");
foreach (var diagnostic in runResult.Diagnostics)
{
    LessonConsole.Bullet(Display.Diagnostic(diagnostic));
}

LessonConsole.Section("Contract");
LessonConsole.Result(
    "marked classes",
    tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>()
        .Count(declaration => declaration.AttributeLists.Count > 0));
LessonConsole.Result("generated sources", runResult.GeneratedSources.Length);
LessonConsole.Result("diagnostics", runResult.Diagnostics.Length);
LessonConsole.Note("The [Audited] attribute itself comes from RegisterPostInitializationOutput, not from the consumer.");
LessonConsole.Note("A marked type that is not partial gets a diagnostic at its identifier instead of a generated file.");

[Generator]
public sealed class AuditManifestGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor PartialRequired = new(
        id: "AUD001",
        title: "Audited type must be partial",
        messageFormat: "Type '{0}' must be partial so its audit manifest can extend it",
        category: "Audit",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static postInitialization =>
        {
            postInitialization.AddSource("AuditedAttribute.g.cs", """
namespace Companion.Audit
{
    [System.AttributeUsage(System.AttributeTargets.Class)]
    internal sealed class AuditedAttribute : System.Attribute
    {
    }
}
""");
        });

        var targets = context.SyntaxProvider.ForAttributeWithMetadataName(
            "Companion.Audit.AuditedAttribute",
            predicate: static (node, _) => node is ClassDeclarationSyntax,
            transform: static (context, _) =>
            {
                var declaration = (ClassDeclarationSyntax)context.TargetNode;
                return new AuditTarget(
                    declaration.Identifier.Text,
                    declaration.Modifiers.Any(SyntaxKind.PartialKeyword),
                    declaration.Identifier.GetLocation());
            });

        context.RegisterSourceOutput(targets, static (production, target) =>
        {
            if (!target.IsPartial)
            {
                production.ReportDiagnostic(Diagnostic.Create(
                    PartialRequired,
                    target.Location,
                    target.Name));
                return;
            }

            var source =
                "namespace Generated\n" +
                "{\n" +
                "    public partial class " + target.Name + "\n" +
                "    {\n" +
                "        public static string AuditName => \"" + target.Name + "\";\n" +
                "    }\n" +
                "}";

            production.AddSource(target.Name + ".Audit.g.cs", source);
        });
    }
}

public sealed record AuditTarget(string Name, bool IsPartial, Location Location);
