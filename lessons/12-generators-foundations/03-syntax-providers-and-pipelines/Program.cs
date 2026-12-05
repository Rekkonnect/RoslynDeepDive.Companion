using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Syntax providers and pipelines: a command catalog");

//lang=C#
var source = """
public sealed record CreateOrderCommand(string CustomerId, int ItemCount);
public sealed record CancelOrderCommand(string OrderId);
public sealed record EmptyCommand();
public sealed class OrderService
{
    public void Run() { }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "CommandPipelineDemo");
var driver = CSharpGeneratorDriver.Create(new CommandCatalogGenerator().AsSourceGenerator());
var runResult = driver.RunGenerators(compilation).GetRunResult().Results.Single();

LessonConsole.Section("Commands that survived the pipeline");
foreach (var generated in runResult.GeneratedSources)
{
    var literal = CSharpSyntaxTree.ParseText(generated.SourceText.ToString())
        .GetRoot()
        .DescendantNodes()
        .OfType<LiteralExpressionSyntax>()
        .Single();
    LessonConsole.Result(generated.HintName, literal.Token.ValueText);
}

LessonConsole.Section("Pipeline counts");
LessonConsole.Result(
    "record declarations",
    tree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().Count());
LessonConsole.Result("generated sources", runResult.GeneratedSources.Length);
LessonConsole.Note("EmptyCommand has zero positional parameters, so the Where step drops it.");
LessonConsole.Note("Values arrive in source order, so their generated files do too.");

[Generator]
public sealed class CommandCatalogGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var commands = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => node is RecordDeclarationSyntax,
                transform: static (context, _) =>
                {
                    var declaration = (RecordDeclarationSyntax)context.Node;
                    var parameterCount = declaration.ParameterList?.Parameters.Count ?? 0;
                    return new CommandInfo(declaration.Identifier.Text, parameterCount);
                })
            .Where(static info => info.ParameterCount > 0);

        context.RegisterSourceOutput(commands, static (production, info) =>
        {
            var source =
                "namespace Generated\n" +
                "{\n" +
                "    public static class " + info.Name + "Info\n" +
                "    {\n" +
                "        public const string Description = \"" + info.Name + ":" + info.ParameterCount + "\";\n" +
                "    }\n" +
                "}";

            production.AddSource(info.Name + ".Info.g.cs", source);
        });
    }
}

public sealed record CommandInfo(string Name, int ParameterCount);
