using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Generated code rebinds the program: two analyses of one checkout");

//lang=C#
var source = """
public static class Checkout
{
    public static int Complete()
    {
        return Metrics.Counter("checkout.completed");
    }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "RebindDemo");

var firstErrors = compilation.GetDiagnostics()
    .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
    .ToArray();

LessonConsole.Section("First analysis: hand-written source only");
LessonConsole.Result("errors", firstErrors.Length);
foreach (var error in firstErrors)
{
    LessonConsole.Bullet(Display.Diagnostic(error));
}

var driver = (GeneratorDriver)CSharpGeneratorDriver.Create(new MetricsGenerator().AsSourceGenerator());
driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var updated, out var generatorDiagnostics);

LessonConsole.Section("The generator adds a missing type");
LessonConsole.Result("generator diagnostics", generatorDiagnostics.Length);
var generated = driver.GetRunResult().Results.Single().GeneratedSources;
LessonConsole.Result("generated sources", generated.Length);
foreach (var item in generated)
{
    LessonConsole.Result("hint", item.HintName);
}

LessonConsole.Section("Second analysis: hand-written plus generated");
var secondErrors = updated.GetDiagnostics()
    .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
    .ToArray();
LessonConsole.Result("errors", secondErrors.Length);

var invocation = tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().Single();
var model = updated.GetSemanticModel(tree);
var method = model.GetSymbolInfo(invocation).Symbol;
LessonConsole.Result("call binds to", method is null ? "none" : Display.Symbol(method));

LessonConsole.Section("The first snapshot did not change");
LessonConsole.Result(
    "errors in the original compilation",
    compilation.GetDiagnostics().Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
LessonConsole.Note("Adding generated trees produces a new compilation; the first one remains a snapshot of the hand-written code.");
LessonConsole.Note("The second analysis is the program that would be emitted.");

[Generator]
public sealed class MetricsGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var metricsMissing = context.CompilationProvider.Select(
            static (compilation, _) => compilation.GetTypeByMetadataName("Metrics") is null);

        context.RegisterSourceOutput(metricsMissing, static (production, shouldGenerate) =>
        {
            if (!shouldGenerate)
            {
                return;
            }

            production.AddSource("Metrics.g.cs", """
public static class Metrics
{
    public static int Counter(string name) => name.Length;
}
""");
        });
    }
}
