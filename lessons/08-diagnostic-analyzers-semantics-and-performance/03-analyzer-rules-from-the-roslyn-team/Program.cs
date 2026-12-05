using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Roslyn team rules: precise spans, snapshots and cheap filters");

LessonConsole.Section("Report at the smallest node that explains the problem");

//lang=C#
var styleSource = """
namespace Validation;

public static class RangeCheck
{
    public static int Clamp(int value)
    {
        if (value < 0)
        {
            return 0;
        }
        else
        {
            return value;
        }
    }
}
""";

var (styleCompilation, styleTree) = CompilationFactory.CreateWithTree(styleSource, "PreciseLocation");
var styleDiagnostics = await styleCompilation
    .WithAnalyzers([new ElseAfterReturnAnalyzer()])
    .GetAnalyzerDiagnosticsAsync();
foreach (var diagnostic in styleDiagnostics)
{
    LessonConsole.Bullet(Display.Diagnostic(diagnostic));
}

var ifStatement = styleTree.GetRoot().DescendantNodes().OfType<IfStatementSyntax>().Single();
LessonConsole.Result("else keyword", Display.Location(ifStatement.Else!.ElseKeyword.GetLocation()));
LessonConsole.Result("whole if statement", Display.Location(ifStatement.GetLocation()));

LessonConsole.Section("A compilation is a snapshot, not a mutable document");

const string versionOne = "public static class Calculator { public static int Compute() => 1; }";
const string versionTwo = "public static class Calculator { public static int Calculate() => 1; }";

var (firstCompilation, firstTree) = CompilationFactory.CreateWithTree(versionOne, "SnapshotOne");
var compute = firstCompilation.GetTypeByMetadataName("Calculator")!
    .GetMembers("Compute")
    .OfType<IMethodSymbol>()
    .Single();
var secondCompilation = firstCompilation.ReplaceSyntaxTree(firstTree, CompilationFactory.Parse(versionTwo));
var calculate = secondCompilation.GetTypeByMetadataName("Calculator")!
    .GetMembers("Calculate")
    .OfType<IMethodSymbol>()
    .Single();

LessonConsole.Result("first symbol", Display.Symbol(compute));
LessonConsole.Result("second symbol", Display.Symbol(calculate));
LessonConsole.Result("same instance", ReferenceEquals(compute, calculate));
LessonConsole.Result("first declaration", compute.DeclaringSyntaxReferences.Single().GetSyntax().ToString());

LessonConsole.Section("Filter cheap syntax before asking for a symbol");

//lang=C#
var auditSource = """
namespace Audit;

public static class AuditLog
{
    public static void Write(string message) { }
    public static void Save() { }

    public static void Run()
    {
        Write("one");
        Write("two");
        Save();
        Save();
        Write("three");
    }
}
""";

FilteredInvocationAnalyzer.Reset();
var (auditCompilation, _) = CompilationFactory.CreateWithTree(auditSource, "Filter");
var auditDiagnostics = await auditCompilation
    .WithAnalyzers([new FilteredInvocationAnalyzer()])
    .GetAnalyzerDiagnosticsAsync();

LessonConsole.Result("invocations seen", FilteredInvocationAnalyzer.Seen);
LessonConsole.Result("semantic queries", FilteredInvocationAnalyzer.SemanticQueries);
LessonConsole.Result("diagnostics", auditDiagnostics.Length);
LessonConsole.Note("The other two invocations were ruled out by their simple name before any binding.");

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ElseAfterReturnAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor Rule = new(
        id: "RDD0901",
        title: "Avoid else after a returning branch",
        messageFormat: "Remove the else after a returning branch",
        category: "Style",
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeIf, SyntaxKind.IfStatement);
    }

    private static void AnalyzeIf(SyntaxNodeAnalysisContext context)
    {
        var statement = (IfStatementSyntax)context.Node;
        if (statement.Else is null || !EndsWithJump(statement.Statement))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, statement.Else.ElseKeyword.GetLocation()));
    }

    private static bool EndsWithJump(StatementSyntax statement)
    {
        var last = statement is BlockSyntax block ? block.Statements.LastOrDefault() : statement;
        return last is ReturnStatementSyntax or ThrowStatementSyntax;
    }
}

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FilteredInvocationAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor Rule = new(
        id: "RDD0902",
        title: "Audit writes need a category",
        messageFormat: "Audit write '{0}' has no category",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    internal static int Seen;
    internal static int SemanticQueries;

    public static void Reset()
    {
        Seen = 0;
        SemanticQueries = 0;
    }

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        Interlocked.Increment(ref Seen);

        var invocation = (InvocationExpressionSyntax)context.Node;
        if (invocation.Expression is not IdentifierNameSyntax identifier ||
            identifier.Identifier.Text != "Write")
        {
            return;
        }

        Interlocked.Increment(ref SemanticQueries);
        if (context.SemanticModel.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method ||
            method.Name != "Write" ||
            method.ContainingType?.Name != "AuditLog")
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, identifier.GetLocation(), method.Name));
    }
}
