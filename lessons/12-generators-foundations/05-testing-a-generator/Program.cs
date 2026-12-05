using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Testing a generator: recorded expectations for a service catalog");

var cases = new (string Label, string Source, string[] Hints, string ExpectedText)[]
{
    (
        "two members",
        "public interface IOrderService { void Submit(); bool Cancel(int id); }",
        ["IOrderService.Contract.g.cs"],
        Expect("IOrderService", 2)),
    (
        "empty interface",
        "public interface IClockService { }",
        ["IClockService.Contract.g.cs"],
        Expect("IClockService", 0)),
    (
        "unrelated interface",
        "public interface IRepository<T> { T Get(int id); }",
        [],
        string.Empty),
};

var failures = 0;
foreach (var (Label, Source, Hints, ExpectedText) in cases)
{
    var generated = Run(Source);
    var hints = generated.Select(item => item.HintName).ToArray();
    var hintsMatch = hints.SequenceEqual(Hints);
    var textMatches = generated.Length == 0 ||
        Normalize(generated[0].SourceText.ToString()) == ExpectedText;
    var passed = hintsMatch && textMatches;
    failures += passed ? 0 : 1;

    LessonConsole.Result(Label, passed ? "PASS" : "FAIL");
    foreach (var hint in hints)
    {
        LessonConsole.Bullet("hint " + hint);
    }

    if (!hintsMatch)
    {
        LessonConsole.Bullet("hint names differ from the recorded expectation");
    }

    if (!textMatches)
    {
        LessonConsole.Bullet("generated text differs from the recorded expectation");
    }
}

LessonConsole.Section("Why this is a test, not a demo");
LessonConsole.Result("cases", cases.Length);
LessonConsole.Result("failures", failures);
LessonConsole.Note("The hint name and the exact text are recorded here; a changed generator fails the check.");
LessonConsole.Note("A real project uses Microsoft.CodeAnalysis.Testing; this lab runs the driver directly to stay in-process.");
Environment.ExitCode = failures == 0 ? 0 : 1;

static GeneratedSourceResult[] Run(string source)
{
    var (compilation, _) = CompilationFactory.CreateWithTree(source, "GeneratorTest");
    var driver = CSharpGeneratorDriver.Create(new ServiceContractGenerator().AsSourceGenerator());
    return [.. driver.RunGenerators(compilation).GetRunResult().Results.Single().GeneratedSources];
}

static string Expect(string name, int members)
{
    return string.Join("\n", new[]
    {
        "namespace Generated",
        "{",
        "    public static class " + name + "Contract",
        "    {",
        "        public const string Name = \"" + name + "\";",
        "        public const int Members = " + members + ";",
        "    }",
        "}",
    });
}

static string Normalize(string text) => text.Replace("\r\n", "\n");

[Generator]
public sealed class ServiceContractGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var contracts = context.SyntaxProvider.CreateSyntaxProvider(
            predicate: static (node, _) =>
                node is InterfaceDeclarationSyntax declaration &&
                declaration.Identifier.Text.EndsWith("Service", StringComparison.Ordinal),
            transform: static (context, _) =>
            {
                var declaration = (InterfaceDeclarationSyntax)context.Node;
                return new ServiceContract(declaration.Identifier.Text, declaration.Members.Count);
            });

        context.RegisterSourceOutput(contracts, static (production, contract) =>
        {
            var source = string.Join("\n", new[]
            {
                "namespace Generated",
                "{",
                "    public static class " + contract.Name + "Contract",
                "    {",
                "        public const string Name = \"" + contract.Name + "\";",
                "        public const int Members = " + contract.MemberCount + ";",
                "    }",
                "}",
            });

            production.AddSource(contract.Name + ".Contract.g.cs", source);
        });
    }
}

public sealed record ServiceContract(string Name, int MemberCount);
