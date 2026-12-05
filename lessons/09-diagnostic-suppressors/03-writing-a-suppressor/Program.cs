using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Writing a suppressor: the sanctioned exception");

//lang=C#
var source = """
using System;
using System.Threading;

[AttributeUsage(AttributeTargets.Method)]
public sealed class RetryBackoffAttribute : Attribute
{
    public RetryBackoffAttribute(int milliseconds) => Milliseconds = milliseconds;

    public int Milliseconds { get; }
}

public static class RetryPolicy
{
    [RetryBackoff(200)]
    public static void Execute(Action action)
    {
        action();
        Thread.Sleep(200);
    }
}

public static class Startup
{
    public static void Warmup()
    {
        Thread.Sleep(10);
    }
}
""";

LessonConsole.Section("The source");
LessonConsole.Code(source.Trim());

var compilation = CompilationFactory.Create(source, "SuppressorDemo");

LessonConsole.Section("The analyzer reports both sleeps");
var analyzerOnly = (await RunAsync(compilation, new BlockingSleepAnalyzer()))
    .OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start)
    .ToArray();
foreach (var diagnostic in analyzerOnly)
{
    LessonConsole.Bullet(Display.Diagnostic(diagnostic));
}

LessonConsole.Section("The suppressor keeps only the attributed backoff");
var suppressor = new RetryBackoffSuppressor();
var withSuppressor = await RunAsync(compilation, new BlockingSleepAnalyzer(), suppressor);
var remaining = withSuppressor
    .Where(diagnostic => !diagnostic.IsSuppressed)
    .OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start)
    .ToArray();
var suppressed = withSuppressor
    .Where(diagnostic => diagnostic.IsSuppressed)
    .OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start)
    .ToArray();

LessonConsole.Result("reports including suppressed", withSuppressor.Length);
LessonConsole.Result("suppressed", suppressed.Length);
foreach (var diagnostic in remaining)
{
    LessonConsole.Bullet($"remaining: {Display.Diagnostic(diagnostic)}");
}

foreach (var diagnostic in suppressed)
{
    var information = diagnostic.GetSuppressionInfo(compilation);
    if (information is null)
    {
        continue;
    }

    foreach (var suppression in information.ProgrammaticSuppressions)
    {
        LessonConsole.Bullet(
            $"justification: {suppression.Descriptor.Justification}");
    }
}

LessonConsole.Note("The rule checks syntax, then the operation, then the enclosing symbol.");
LessonConsole.Note("A sleep without [RetryBackoff] is still reported; the suppressor never reports one.");

static async Task<ImmutableArray<Diagnostic>> RunAsync(
    Compilation compilation,
    params DiagnosticAnalyzer[] analyzers)
{
    var withAnalyzers = compilation.WithAnalyzers(
        [.. analyzers],
        new CompilationWithAnalyzersOptions(
            new AnalyzerOptions([]),
            onAnalyzerException: null,
            concurrentAnalysis: false,
            logAnalyzerExecutionTime: false,
            reportSuppressedDiagnostics: true));

    return await withAnalyzers.GetAnalyzerDiagnosticsAsync();
}

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BlockingSleepAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "LAB3001";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "Blocking sleep in application code",
        "Thread.Sleep appears in '{0}'",
        "Concurrency",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken).Symbol is not IMethodSymbol
            {
                Name: "Sleep",
                ContainingType: { } containingType,
            } ||
            containingType.ToDisplayString() != "System.Threading.Thread")
        {
            return;
        }

        var enclosing = context.SemanticModel.GetEnclosingSymbol(invocation.SpanStart, context.CancellationToken);
        context.ReportDiagnostic(Diagnostic.Create(
            Descriptor,
            invocation.GetLocation(),
            enclosing?.Name ?? "the global scope"));
    }
}

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RetryBackoffSuppressor : DiagnosticSuppressor
{
    private static readonly SuppressionDescriptor Descriptor = new(
        "SP3001",
        BlockingSleepAnalyzer.DiagnosticId,
        "A deliberate retry backoff is the sanctioned place to block the thread");

    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions => [Descriptor];

    public override void ReportSuppressions(SuppressionAnalysisContext context)
    {
        foreach (var diagnostic in context.ReportedDiagnostics)
        {
            if (IsAttributedBackoff(context, diagnostic))
            {
                context.ReportSuppression(Suppression.Create(Descriptor, diagnostic));
            }
        }
    }

    private static bool IsAttributedBackoff(SuppressionAnalysisContext context, Diagnostic diagnostic)
    {
        if (diagnostic.Id != Descriptor.SuppressedDiagnosticId ||
            diagnostic.Location.SourceTree is not { } tree)
        {
            return false;
        }

        var root = tree.GetRoot(context.CancellationToken);
        var invocation = root.FindToken(diagnostic.Location.SourceSpan.Start).Parent?
            .AncestorsAndSelf()
            .OfType<InvocationExpressionSyntax>()
            .FirstOrDefault();
        if (invocation is null)
        {
            return false;
        }

        var semanticModel = context.GetSemanticModel(tree);
        var operation = semanticModel.GetOperation(invocation, context.CancellationToken);
        if (operation is not IInvocationOperation
            {
                TargetMethod: { Name: "Sleep", ContainingType: { } containingType },
            } ||
            containingType.ToDisplayString() != "System.Threading.Thread")
        {
            return false;
        }

        var enclosing = semanticModel.GetEnclosingSymbol(invocation.SpanStart, context.CancellationToken);
        return enclosing is IMethodSymbol method &&
            method.GetAttributes().Any(attribute => attribute.AttributeClass?.Name == "RetryBackoffAttribute");
    }
}
