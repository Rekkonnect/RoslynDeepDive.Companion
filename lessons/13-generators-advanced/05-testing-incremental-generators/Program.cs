using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Testing incremental generators: what re-runs after an edit");

var baseline = "public class Widget { }";
var scenarios = new (string Label, string First, string Second, string Expected)[]
{
    ("comment-only edit", baseline, "// a comment changes trivia only\npublic class Widget { }", "Unchanged"),
    ("rename", baseline, "public class Sprocket { }", "Modified"),
    ("added class", baseline, "public class Widget { }\npublic class Gadget { }", "New,Unchanged"),
};

var failures = 0;
foreach (var (Label, First, Second, Expected) in scenarios)
{
    var actual = StepReasons(First, Second);
    var passed = actual == Expected;
    failures += passed ? 0 : 1;

    LessonConsole.Result(Label, actual + (passed ? " [PASS]" : " [FAIL]"));
}

LessonConsole.Section("Summary");
LessonConsole.Result("scenarios", scenarios.Length);
LessonConsole.Result("failures", failures);
LessonConsole.Note("Only a tracked step can show this behavior; comparing generated text alone cannot distinguish a cached run from a recomputed one.");
LessonConsole.Note("RunGeneratorsAndUpdateCompilation keeps the driver's cache between the two compilations.");
Environment.ExitCode = failures == 0 ? 0 : 1;

static string StepReasons(string first, string second)
{
    var options = new GeneratorDriverOptions(
        IncrementalGeneratorOutputKind.None,
        trackIncrementalGeneratorSteps: true);
    GeneratorDriver driver = CSharpGeneratorDriver.Create(
        generators: [new WidgetNameGenerator().AsSourceGenerator()],
        driverOptions: options);

    driver = driver.RunGenerators(Compile(first));
    driver = driver.RunGeneratorsAndUpdateCompilation(Compile(second), out _, out _);

    return string.Join(
        ",",
        driver.GetRunResult().Results.Single().TrackedSteps["WidgetNames"]
            .SelectMany(step => step.Outputs)
            .Select(output => output.Reason.ToString())
            .Distinct()
            .OrderBy(reason => reason, StringComparer.Ordinal));
}

static CSharpCompilation Compile(string source)
{
    var (compilation, _) = CompilationFactory.CreateWithTree(source, "IncrementalTest");
    return compilation;
}

[Generator]
public sealed class WidgetNameGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var names = context.SyntaxProvider.CreateSyntaxProvider(
            predicate: static (node, _) => node is ClassDeclarationSyntax,
            transform: static (context, _) =>
                ((ClassDeclarationSyntax)context.Node).Identifier.Text)
            .WithTrackingName("WidgetNames");

        context.RegisterSourceOutput(names, static (production, name) =>
        {
            production.AddSource(
                name + ".Widget.g.cs",
                "namespace Generated\n{\n    public static class " + name + "Widget\n    {\n        public const string Name = \"" + name + "\";\n    }\n}");
        });
    }
}
