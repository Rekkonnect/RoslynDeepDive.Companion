using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("The shape of a rule: one decision, three kinds of evidence");

//lang=C#
var source = """
using System;
using System.Threading.Tasks;

namespace Import;

public sealed class ImportJob
{
    public Task RunAsync(string cancellationToken) => Task.CompletedTask;

    public Task RunQualifiedAsync(System.Threading.CancellationToken cancellationToken) => Task.CompletedTask;

    public void Poll(string cancellationToken)
    {
        Console.WriteLine(cancellationToken);
    }

    public void Stop(string cancellationToken)
    {
    }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "RuleShape");

var analyzers = new (string Label, DiagnosticAnalyzer Analyzer)[]
{
    ("Syntax action: token text", new SyntaxParameterAnalyzer()),
    ("Symbol action: bound parameter", new SymbolParameterAnalyzer()),
    ("Operation action: parameter reference", new OperationParameterAnalyzer()),
};

foreach (var (label, analyzer) in analyzers)
{
    var diagnostics = await compilation
        .WithAnalyzers([analyzer])
        .GetAnalyzerDiagnosticsAsync();

    LessonConsole.Section(label);
    foreach (var diagnostic in diagnostics.OrderBy(item => item.Location.SourceSpan.Start))
    {
        LessonConsole.Bullet(Display.Diagnostic(diagnostic));
    }

    LessonConsole.Result("diagnostics", diagnostics.Length);
}

LessonConsole.Section("What the counts show");
LessonConsole.Bullet("Syntax reads only the type text, so the fully qualified CancellationToken is a false positive.");
LessonConsole.Bullet("Symbol sees every declaration, including the parameter that is never used.");
LessonConsole.Bullet("Operation sees only references, so unused parameters never reach the rule.");
LessonConsole.Note("The rule is the same in all three; the action kind decides which evidence arrives.");

internal static class CancellationTokenRule
{
    public static readonly DiagnosticDescriptor Rule = new(
        id: "RDD0501",
        title: "CancellationToken parameters should use CancellationToken",
        messageFormat: "Parameter '{0}' is named cancellationToken but has type '{1}'",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static bool IsMisnamed(IParameterSymbol parameter)
    {
        return parameter.Name == "cancellationToken" &&
            parameter.Type.ToDisplayString() != "System.Threading.CancellationToken";
    }
}

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SyntaxParameterAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [CancellationTokenRule.Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeParameter, SyntaxKind.Parameter);
    }

    private static void AnalyzeParameter(SyntaxNodeAnalysisContext context)
    {
        var parameter = (ParameterSyntax)context.Node;
        if (parameter.Identifier.Text != "cancellationToken")
        {
            return;
        }

        var typeText = parameter.Type?.ToString() ?? "?";
        if (typeText == "CancellationToken")
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            CancellationTokenRule.Rule,
            parameter.Identifier.GetLocation(),
            parameter.Identifier.Text,
            typeText));
    }
}

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SymbolParameterAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [CancellationTokenRule.Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(AnalyzeParameter, SymbolKind.Parameter);
    }

    private static void AnalyzeParameter(SymbolAnalysisContext context)
    {
        var parameter = (IParameterSymbol)context.Symbol;
        if (!CancellationTokenRule.IsMisnamed(parameter))
        {
            return;
        }

        var location = parameter.Locations.FirstOrDefault(candidate => candidate.IsInSource);
        if (location is null)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            CancellationTokenRule.Rule,
            location,
            parameter.Name,
            parameter.Type.ToDisplayString()));
    }
}

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class OperationParameterAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [CancellationTokenRule.Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(AnalyzeReference, OperationKind.ParameterReference);
    }

    private static void AnalyzeReference(OperationAnalysisContext context)
    {
        var reference = (IParameterReferenceOperation)context.Operation;
        if (!CancellationTokenRule.IsMisnamed(reference.Parameter))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            CancellationTokenRule.Rule,
            reference.Syntax.GetLocation(),
            reference.Parameter.Name,
            reference.Parameter.Type.ToDisplayString()));
    }
}
