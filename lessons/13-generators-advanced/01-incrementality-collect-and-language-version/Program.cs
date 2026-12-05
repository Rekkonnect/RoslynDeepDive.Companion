using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Incrementality, .Collect and language version: an index of classes");

//lang=C#
var first = """
public class Alpha { }
public class Beta { }
""";

//lang=C#
var edited = """
// The comment changes trivia, not class names.
public class Alpha { }
public class Beta { }
public class Gamma { }
""";

var driver = (GeneratorDriver)CSharpGeneratorDriver.Create(
    generators: [new ClassIndexGenerator().AsSourceGenerator()],
    parseOptions: CompilationFactory.ParseOptions,
    driverOptions: new GeneratorDriverOptions(
        IncrementalGeneratorOutputKind.None,
        trackIncrementalGeneratorSteps: true));

driver = driver.RunGeneratorsAndUpdateCompilation(Compile(first), out _, out _);
var firstRun = driver.GetRunResult().Results.Single();

LessonConsole.Section("First run: two classes");
LessonConsole.Result("generated sources", firstRun.GeneratedSources.Length);
foreach (var generated in firstRun.GeneratedSources)
{
    LessonConsole.Result("file", generated.HintName);
}

driver = driver.RunGeneratorsAndUpdateCompilation(Compile(edited), out _, out _);
var secondRun = driver.GetRunResult().Results.Single();

LessonConsole.Section("Second run: one class added");
LessonConsole.Result("per-class step", Reasons(secondRun, "ClassName"));
LessonConsole.Result("collected step", Reasons(secondRun, "AllClassNames"));
LessonConsole.Result("generated sources", secondRun.GeneratedSources.Length);

driver = driver.RunGeneratorsAndUpdateCompilation(Compile(edited), out _, out _);
var thirdRun = driver.GetRunResult().Results.Single();

LessonConsole.Section("Third run: identical text");
LessonConsole.Result("per-class step", Reasons(thirdRun, "ClassName"));
LessonConsole.Result("collected step", Reasons(thirdRun, "AllClassNames"));

var index = thirdRun.GeneratedSources.Single(source => source.HintName == "ClassIndex.g.cs");
LessonConsole.Result("language version", CompilationFactory.ParseOptions.LanguageVersion);
LessonConsole.Result(
    "index syntax",
    index.SourceText.ToString().Contains("Names = [", StringComparison.Ordinal)
        ? "collection expression"
        : "array initializer");
LessonConsole.Note("The collected array is one cached value, so one added class marks it Modified while the other items stay Unchanged.");
LessonConsole.Note("On the third run the collected step is Cached: its input did not change, so Roslyn skipped it entirely.");
LessonConsole.Note("The generator reads the language version from ParseOptionsProvider and only emits a collection expression when the target supports it.");

static CSharpCompilation Compile(string source)
{
    var tree = CompilationFactory.Parse(source, CompilationFactory.ParseOptions);
    return CompilationFactory.Create([tree], "IncrementalIndexDemo");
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
public sealed class ClassIndexGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var names = context.SyntaxProvider.CreateSyntaxProvider(
            predicate: static (node, _) => node is ClassDeclarationSyntax,
            transform: static (context, _) =>
                ((ClassDeclarationSyntax)context.Node).Identifier.Text)
            .WithTrackingName("ClassName");

        var allNames = names.Collect().WithTrackingName("AllClassNames");
        var languageVersion = context.ParseOptionsProvider.Select(
            static (options, _) =>
                options is CSharpParseOptions csharp ? csharp.LanguageVersion : LanguageVersion.Default);

        context.RegisterSourceOutput(names, static (production, name) =>
        {
            production.AddSource(
                name + ".Marker.g.cs",
                "namespace Generated\n{\n    public static class " + name + "Marker\n    {\n        public const string Name = \"" + name + "\";\n    }\n}");
        });

        context.RegisterSourceOutput(allNames.Combine(languageVersion), static (production, item) =>
        {
            var (classNames, version) = item;
            var values = string.Join(", ", classNames.Select(name => "\"" + name + "\""));
            var collection = version >= LanguageVersion.CSharp12
                ? "[" + values + "]"
                : "new[] { " + values + " }";
            var source =
                "namespace Generated\n" +
                "{\n" +
                "    public static class ClassIndex\n" +
                "    {\n" +
                "        public static readonly string[] Names = " + collection + ";\n" +
                "    }\n" +
                "}";

            production.AddSource("ClassIndex.g.cs", source);
        });
    }
}
