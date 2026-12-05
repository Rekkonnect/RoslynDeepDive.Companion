using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("The analyzer model: descriptor, registration and driver");

//lang=C#
var source = """
namespace Scheduling;

public sealed class SlotPicker
{
    public string Pick(int hour)
    {
        switch (hour)
        {
            case 9:
                return "morning";
            case 13:
                return "afternoon";
        }

        return "closed";
    }
}
""";

var analyzer = new SwitchDefaultAnalyzer();
var attribute = typeof(SwitchDefaultAnalyzer)
    .GetCustomAttributes(typeof(DiagnosticAnalyzerAttribute), inherit: false)
    .OfType<DiagnosticAnalyzerAttribute>()
    .Single();

LessonConsole.Section("The rule's public contract");
LessonConsole.Result("descriptor id", SwitchDefaultAnalyzer.Rule.Id);
LessonConsole.Result("title", SwitchDefaultAnalyzer.Rule.Title);
LessonConsole.Result("message format", SwitchDefaultAnalyzer.Rule.MessageFormat);
LessonConsole.Result("category", SwitchDefaultAnalyzer.Rule.Category);
LessonConsole.Result("default severity", SwitchDefaultAnalyzer.Rule.DefaultSeverity);
LessonConsole.Result("enabled by default", SwitchDefaultAnalyzer.Rule.IsEnabledByDefault);
LessonConsole.Result("discovery languages", string.Join(", ", attribute.Languages));
LessonConsole.Result("supported diagnostics", analyzer.SupportedDiagnostics.Length);
LessonConsole.Result("before the driver", "constructed only; nothing has been analyzed");

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "AnalyzerModel");
var diagnostics = await compilation
    .WithAnalyzers([analyzer])
    .GetAnalyzerDiagnosticsAsync();

LessonConsole.Section("The driver runs the callback");
LessonConsole.Result("analyzer diagnostics", diagnostics.Length);
foreach (var diagnostic in diagnostics.OrderBy(item => item.Location.SourceSpan.Start))
{
    LessonConsole.Bullet(Display.Diagnostic(diagnostic));
}

LessonConsole.Result("compiler diagnostics", compilation.GetDiagnostics().Length);
LessonConsole.Note("SupportedDiagnostics is the promise, Initialize is the registration, and WithAnalyzers is the driver.");
LessonConsole.Note("The attribute is the discovery marker; a constructed analyzer does nothing until a host drives it.");

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SwitchDefaultAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor Rule = new(
        id: "RDD0101",
        title: "Switch statement has no default arm",
        messageFormat: "Switch on '{0}' has no default arm",
        category: "Reliability",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A default arm documents what happens for values the cases do not cover.");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeSwitch, SyntaxKind.SwitchStatement);
    }

    private static void AnalyzeSwitch(SyntaxNodeAnalysisContext context)
    {
        var statement = (SwitchStatementSyntax)context.Node;
        var hasDefault = statement.Sections
            .SelectMany(section => section.Labels)
            .Any(label => label.IsKind(SyntaxKind.DefaultSwitchLabel));

        if (hasDefault)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            Rule,
            statement.SwitchKeyword.GetLocation(),
            statement.Expression.ToString()));
    }
}
