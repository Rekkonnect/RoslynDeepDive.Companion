using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Your first incremental generator: an enum catalog");

//lang=C#
var source = """
public enum TicketStatus
{
    New,
    Open,
    Closed,
}

public enum Severity
{
    Low,
    High,
}

public sealed class Ticket
{
    public TicketStatus Status { get; set; }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "EnumCatalogDemo");
var driver = CSharpGeneratorDriver.Create(new EnumCatalogGenerator().AsSourceGenerator());
var runResult = driver.RunGenerators(compilation).GetRunResult().Results.Single();

LessonConsole.Section("Generated files");
foreach (var generated in runResult.GeneratedSources)
{
    var root = CSharpSyntaxTree.ParseText(generated.SourceText.ToString()).GetRoot();
    var className = root.DescendantNodes()
        .OfType<ClassDeclarationSyntax>()
        .Single()
        .Identifier
        .Text;
    var names = root.DescendantNodes()
        .OfType<LiteralExpressionSyntax>()
        .Select(literal => literal.Token.ValueText);
    LessonConsole.Result(generated.HintName, className + ": " + string.Join(", ", names));
}

LessonConsole.Section("What the pipeline selected");
LessonConsole.Result("enum declarations", tree.GetRoot().DescendantNodes().OfType<EnumDeclarationSyntax>().Count());
LessonConsole.Result("generated sources", runResult.GeneratedSources.Length);
LessonConsole.Note("Only enums enter the pipeline; the Ticket class is ignored by the predicate.");
LessonConsole.Note("Each enum declaration becomes one cached value, so the transform only needs its name and members.");

[Generator]
public sealed class EnumCatalogGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var catalogs = context.SyntaxProvider.CreateSyntaxProvider(
            predicate: static (node, _) => node is EnumDeclarationSyntax,
            transform: static (context, _) =>
            {
                var declaration = (EnumDeclarationSyntax)context.Node;
                var members = string.Join(",", declaration.Members.Select(member => member.Identifier.Text));
                return new EnumCatalog(declaration.Identifier.Text, members);
            });

        context.RegisterSourceOutput(catalogs, static (production, catalog) =>
        {
            var literals = string.Join(
                ", ",
                catalog.Members.Split(',').Select(member => "\"" + member + "\""));
            var source =
                "namespace Generated\n" +
                "{\n" +
                "    public static class " + catalog.Name + "Catalog\n" +
                "    {\n" +
                "        public static readonly string[] Names = new[] { " + literals + " };\n" +
                "    }\n" +
                "}";

            production.AddSource(catalog.Name + ".Catalog.g.cs", source);
        });
    }
}

public sealed record EnumCatalog(string Name, string Members);
