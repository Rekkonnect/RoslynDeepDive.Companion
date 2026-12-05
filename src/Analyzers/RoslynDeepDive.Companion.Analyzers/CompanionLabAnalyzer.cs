using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace RoslynDeepDive.Companion.Analyzers;

/// <summary>
/// Verifies the shape of a companion lab: every program announces itself with
/// LessonConsole.Header, reports at least one LessonConsole.Result, and does not
/// bypass the shared console vocabulary with System.Console.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CompanionLabAnalyzer : DiagnosticAnalyzer
{
    public const string HeaderId = "RDD0001";
    public const string ResultId = "RDD0002";
    public const string ConsoleId = "RDD0003";

    public static readonly DiagnosticDescriptor HeaderRule = new(
        id: HeaderId,
        title: "Companion lab must call LessonConsole.Header",
        messageFormat: "Every companion lab must call LessonConsole.Header",
        category: "Companion",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        customTags: ["CompilationEnd"]);

    public static readonly DiagnosticDescriptor ResultRule = new(
        id: ResultId,
        title: "Companion lab must call LessonConsole.Result",
        messageFormat: "Every companion lab must call LessonConsole.Result at least once",
        category: "Companion",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        customTags: ["CompilationEnd"]);

    public static readonly DiagnosticDescriptor ConsoleRule = new(
        id: ConsoleId,
        title: "Companion lab must use LessonConsole",
        messageFormat: "Use LessonConsole instead of System.Console.{0}",
        category: "Companion",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [HeaderRule, ResultRule, ConsoleRule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var state = new LabState();
            start.RegisterSyntaxNodeAction(
                syntaxContext => AnalyzeInvocation(syntaxContext, state),
                SyntaxKind.InvocationExpression);
            start.RegisterCompilationEndAction(endContext => ReportMissing(endContext, state));
        });
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context, LabState state)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken).Symbol is not IMethodSymbol method)
        {
            return;
        }

        var containingType = method.ContainingType?.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);
        if (containingType == "RoslynDeepDive.Companion.Shared.LessonConsole")
        {
            if (method.Name == "Header")
            {
                state.MarkHeader();
            }
            else if (method.Name == "Result")
            {
                state.MarkResult();
            }
        }
        else if (containingType == "System.Console")
        {
            context.ReportDiagnostic(Diagnostic.Create(
                ConsoleRule,
                invocation.GetLocation(),
                method.Name));
        }
    }

    private static void ReportMissing(CompilationAnalysisContext context, LabState state)
    {
        var firstLocation = context.Compilation.SyntaxTrees
            .Select(tree => tree.GetRoot(context.CancellationToken).GetFirstToken().GetLocation())
            .FirstOrDefault() ?? Location.None;

        if (!state.HasHeader)
        {
            context.ReportDiagnostic(Diagnostic.Create(HeaderRule, firstLocation));
        }

        if (!state.HasResult)
        {
            context.ReportDiagnostic(Diagnostic.Create(ResultRule, firstLocation));
        }
    }

    private sealed class LabState
    {
        private int _hasHeader;
        private int _hasResult;

        public bool HasHeader => Volatile.Read(ref _hasHeader) != 0;

        public bool HasResult => Volatile.Read(ref _hasResult) != 0;

        public void MarkHeader() => Interlocked.Exchange(ref _hasHeader, 1);

        public void MarkResult() => Interlocked.Exchange(ref _hasResult, 1);
    }
}
