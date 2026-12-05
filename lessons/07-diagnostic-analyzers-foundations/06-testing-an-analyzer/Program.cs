using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Testing an analyzer: expected id, severity and span");

var cases = new (string Name, string MarkedSource, bool ExpectReport)[]
{
    (
        "empty catch",
        "class C { void M() { try { } [|catch|] (System.Exception) { } } }",
        true),
    (
        "handled catch",
        "class C { void M() { try { } catch (System.Exception) { System.Console.WriteLine(); } } }",
        false),
    (
        "comment-only catch",
        "class C { void M() { try { } [|catch|] (System.Exception) { /* deliberately ignored */ } } }",
        true),
};

LessonConsole.Section("Cases");
var failures = 0;
foreach (var (Name, MarkedSource, ExpectReport) in cases)
{
    var (text, expectedSpans) = ParseMarkup(MarkedSource);
    var (compilation, _) = CompilationFactory.CreateWithTree(text, "AnalyzerTest");
    var diagnostics = await compilation
        .WithAnalyzers([new EmptyCatchAnalyzer()])
        .GetAnalyzerDiagnosticsAsync();
    var ordered = diagnostics.OrderBy(item => item.Location.SourceSpan.Start).ToArray();

    var spanMatches = expectedSpans.Count == 1 &&
        ordered.Length == 1 &&
        ordered[0].Location.SourceSpan == TextSpan.FromBounds(
            expectedSpans[0].Start,
            expectedSpans[0].Start + expectedSpans[0].Length);
    var pass = ExpectReport
        ? spanMatches &&
            ordered[0].Id == EmptyCatchAnalyzer.Rule.Id &&
            ordered[0].Severity == DiagnosticSeverity.Warning
        : ordered.Length == 0;

    if (pass)
    {
        LessonConsole.Line($"  PASS {Name}");
        continue;
    }

    failures++;
    LessonConsole.Line($"  FAIL {Name}");
    LessonConsole.Result("expected", ExpectReport ? "one diagnostic on the marked span" : "no diagnostics");
    LessonConsole.Result("actual", ordered.Length);
    foreach (var diagnostic in ordered)
    {
        LessonConsole.Bullet(Display.Diagnostic(diagnostic));
    }
}

LessonConsole.Section("Summary");
LessonConsole.Result("passed", $"{cases.Length - failures}/{cases.Length}");
LessonConsole.Note("The markup supplies the span; the harness checks the id, severity, count and exact span.");

return failures == 0 ? 0 : 1;

static (string Text, List<(int Start, int Length)> Spans) ParseMarkup(string markedSource)
{
    var builder = new StringBuilder();
    var spans = new List<(int Start, int Length)>();
    var start = -1;

    for (var index = 0; index < markedSource.Length; index++)
    {
        if (index + 1 < markedSource.Length &&
            markedSource[index] == '[' &&
            markedSource[index + 1] == '|')
        {
            start = builder.Length;
            index++;
            continue;
        }

        if (index + 1 < markedSource.Length &&
            markedSource[index] == '|' &&
            markedSource[index + 1] == ']')
        {
            if (start >= 0)
            {
                spans.Add((start, builder.Length - start));
                start = -1;
            }

            index++;
            continue;
        }

        builder.Append(markedSource[index]);
    }

    return (builder.ToString(), spans);
}

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EmptyCatchAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor Rule = new(
        id: "RDD0601",
        title: "Empty catch block hides failures",
        messageFormat: "Catch block does not handle or log the exception",
        category: "Reliability",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeCatch, SyntaxKind.CatchClause);
    }

    private static void AnalyzeCatch(SyntaxNodeAnalysisContext context)
    {
        var catchClause = (CatchClauseSyntax)context.Node;
        if (catchClause.Block.Statements.Count != 0)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, catchClause.CatchKeyword.GetLocation()));
    }
}
