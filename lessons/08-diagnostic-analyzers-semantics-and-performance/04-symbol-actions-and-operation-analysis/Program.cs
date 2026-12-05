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

LessonConsole.Header("Symbol actions and operation actions: let the host bind for you");

//lang=C#
var source = """
using System;

namespace Workers;

public sealed class CleanupWorker
{
    private static int _runs;
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
    private const int MaxRetries = 3;

    public void Run()
    {
        _runs++;
        Console.WriteLine($"{Interval} {MaxRetries}");
        GC.Collect();
        GC.Collect(2);
        GC.WaitForPendingFinalizers();
    }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "SymbolAndOperation");
var diagnostics = await compilation
    .WithAnalyzers([new WorkerRulesAnalyzer()])
    .GetAnalyzerDiagnosticsAsync();

LessonConsole.Section("Diagnostics in source order");
foreach (var diagnostic in diagnostics.OrderBy(item => item.Location.SourceSpan.Start))
{
    LessonConsole.Bullet(Display.Diagnostic(diagnostic));
}

LessonConsole.Result("total", diagnostics.Length);
LessonConsole.Result("field rule", diagnostics.Count(item => item.Id == WorkerRulesAnalyzer.StaticFieldRule.Id));
LessonConsole.Result("call rule", diagnostics.Count(item => item.Id == WorkerRulesAnalyzer.GcCollectRule.Id));

LessonConsole.Section("Why each action fits");
LessonConsole.Bullet("The field symbol arrives already bound, with its modifiers and accessibility.");
LessonConsole.Bullet("The invocation operation arrives already bound, with TargetMethod and Arguments.");
LessonConsole.Bullet("GC.Collect(2) is outside the call rule because the rule asks for zero arguments.");
LessonConsole.Note("Symbol and operation actions cost binding; the action kind is the input contract.");

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class WorkerRulesAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor StaticFieldRule = new(
        id: "RDD1001",
        title: "Mutable static fields should be readonly or const",
        messageFormat: "Static field '{0}' should be readonly or const",
        category: "Reliability",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor GcCollectRule = new(
        id: "RDD1002",
        title: "Avoid forcing a full garbage collection",
        messageFormat: "GC.Collect() forces a full collection and should be avoided",
        category: "Performance",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [StaticFieldRule, GcCollectRule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(AnalyzeField, SymbolKind.Field);
        context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
    }

    private static void AnalyzeField(SymbolAnalysisContext context)
    {
        var field = (IFieldSymbol)context.Symbol;
        if (field.IsImplicitlyDeclared ||
            !field.IsStatic ||
            field.IsConst ||
            field.IsReadOnly)
        {
            return;
        }

        var location = field.Locations.FirstOrDefault(candidate => candidate.IsInSource);
        if (location is null)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(StaticFieldRule, location, field.Name));
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;
        if (method.Name != "Collect" ||
            method.ContainingType?.ToDisplayString() != "System.GC" ||
            invocation.Arguments.Length != 0)
        {
            return;
        }

        var location = invocation.Syntax is InvocationExpressionSyntax
        {
            Expression: MemberAccessExpressionSyntax memberAccess,
        }
            ? memberAccess.Name.Identifier.GetLocation()
            : invocation.Syntax.GetLocation();

        context.ReportDiagnostic(Diagnostic.Create(GcCollectRule, location));
    }
}
