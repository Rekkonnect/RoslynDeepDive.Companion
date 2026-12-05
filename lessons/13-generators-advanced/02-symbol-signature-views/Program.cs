using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Symbol signature views: a stable route table");

//lang=C#
var source = """
public sealed class OrdersEndpoint
{
    public void Get() { }
    public void Post() { }
    private void Delete() { }
    public static void Health() { }
}

public sealed class UsersEndpoint
{
    public void Get() { }
}
""";

var (compilation, _) = CompilationFactory.CreateWithTree(source, "EndpointViewsDemo");
var driver = (GeneratorDriver)CSharpGeneratorDriver.Create(
    generators: [new EndpointRoutesGenerator().AsSourceGenerator()],
    driverOptions: new GeneratorDriverOptions(
        IncrementalGeneratorOutputKind.None,
        trackIncrementalGeneratorSteps: true));

driver = driver.RunGenerators(compilation);
var firstRun = driver.GetRunResult().Results.Single();

LessonConsole.Section("Generated route constants");
foreach (var generated in firstRun.GeneratedSources)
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

driver = driver.RunGeneratorsAndUpdateCompilation(CompileSame(source), out _, out _);
var secondRun = driver.GetRunResult().Results.Single();

LessonConsole.Section("Second run on an equivalent compilation");
LessonConsole.Result("view step", Reasons(secondRun, "EndpointViews"));
LessonConsole.Note("Each view is a record of strings, so it compares equal even though the second compilation produced new symbols.");
LessonConsole.Note("Private and static methods are left out; only public instance methods describe the routes.");

static CSharpCompilation CompileSame(string source)
{
    var (compilation, _) = CompilationFactory.CreateWithTree(source, "EndpointViewsDemo");
    return compilation;
}

static string Reasons(GeneratorRunResult runResult, string stepName)
{
    return string.Join(
        ",",
        runResult.TrackedSteps[stepName]
            .SelectMany(step => step.Outputs)
            .Select(output => output.Reason.ToString())
            .Distinct()
            .OrderBy(reason => reason, StringComparer.Ordinal));
}

[Generator]
public sealed class EndpointRoutesGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var views = context.SyntaxProvider.CreateSyntaxProvider(
            predicate: static (node, _) =>
                node is ClassDeclarationSyntax declaration &&
                declaration.Identifier.Text.EndsWith("Endpoint", StringComparison.Ordinal),
            transform: static (context, cancellationToken) =>
            {
                var declaration = (ClassDeclarationSyntax)context.Node;
                var symbol = context.SemanticModel.GetDeclaredSymbol(declaration, cancellationToken);
                if (symbol is not INamedTypeSymbol endpoint)
                {
                    return null;
                }

                var verbs = endpoint.GetMembers()
                    .OfType<IMethodSymbol>()
                    .Where(method =>
                        method.DeclaredAccessibility == Accessibility.Public &&
                        !method.IsStatic &&
                        method.MethodKind == MethodKind.Ordinary)
                    .Select(method => method.Name)
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToArray();

                return new EndpointView(endpoint.Name, string.Join(",", verbs));
            })
            .WithTrackingName("EndpointViews");

        context.RegisterSourceOutput(views, static (production, view) =>
        {
            if (view is null)
            {
                return;
            }

            var source =
                "namespace Generated\n" +
                "{\n" +
                "    public static class " + view.Name + "Routes\n" +
                "    {\n" +
                "        public const string Value = \"" + view.Name + ":" + view.Verbs + "\";\n" +
                "    }\n" +
                "}";

            production.AddSource(view.Name + ".Routes.g.cs", source);
        });
    }
}

public sealed record EndpointView(string Name, string Verbs);
