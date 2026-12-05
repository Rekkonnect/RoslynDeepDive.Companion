using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Suppression vs configuration: one justified exception or a global switch");

//lang=C#
var source = """
using System.Threading.Tasks;

public sealed class ReportQueue
{
    private readonly Task<int> _pending = Task.FromResult(3);

    public int Count() => _pending.Result;

    public void DrainForShutdown()
    {
        _pending.Wait();
    }
}
""";

LessonConsole.Section("The source");
LessonConsole.Code(source.Trim());

var compilation = CompilationFactory.Create(source, "SuppressionDemo");

LessonConsole.Section("The analyzer reports every blocking wait");
var analyzerOnly = (await RunAsync(compilation, new BlockingWaitAnalyzer()))
    .OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start)
    .ToArray();
foreach (var diagnostic in analyzerOnly)
{
    LessonConsole.Bullet(Display.Diagnostic(diagnostic));
}

LessonConsole.Section("The suppressor removes one occurrence and records why");
var suppressor = new ShutdownPathSuppressor();
var withSuppressions = await RunAsync(compilation, new BlockingWaitAnalyzer(), suppressor);
var remaining = withSuppressions
    .Where(diagnostic => !diagnostic.IsSuppressed)
    .OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start)
    .ToArray();
var suppressed = withSuppressions
    .Where(diagnostic => diagnostic.IsSuppressed)
    .OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start)
    .ToArray();

LessonConsole.Result("reports including suppressed", withSuppressions.Length);
LessonConsole.Result("suppressed", suppressed.Length);

foreach (var diagnostic in remaining)
{
    LessonConsole.Bullet($"remaining: {Display.Diagnostic(diagnostic)}");
}

foreach (var diagnostic in suppressed)
{
    var suppressionInfo = diagnostic.GetSuppressionInfo(compilation);
    if (suppressionInfo is null)
    {
        continue;
    }

    foreach (var suppression in suppressionInfo.ProgrammaticSuppressions)
    {
        LessonConsole.Bullet(
            $"suppression {suppression.Descriptor.Id} removes {suppression.Descriptor.SuppressedDiagnosticId}");
        LessonConsole.Bullet($"justification: {suppression.Descriptor.Justification}");
    }
}

LessonConsole.Section("Configuration removes the rule, not one occurrence");
var configuredOptions = compilation.Options
    .WithSpecificDiagnosticOptions(new Dictionary<string, ReportDiagnostic>
    {
        [BlockingWaitAnalyzer.DiagnosticId] = ReportDiagnostic.Suppress,
    });
var configured = compilation.WithOptions(configuredOptions);
var configuredReports = await RunAsync(configured, new BlockingWaitAnalyzer());

LessonConsole.Result("reports with severity none", configuredReports.Length);
LessonConsole.Note("The suppressor removed one occurrence and kept a justification.");
LessonConsole.Note("Configuration removed every occurrence and recorded no per-occurrence reason.");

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
public sealed class BlockingWaitAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "LAB1001";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "Synchronous wait on an asynchronous operation",
        "Blocking wait on a task: {0}",
        "Concurrency",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeMemberAccess, SyntaxKind.SimpleMemberAccessExpression);
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (invocation.Expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "Wait" })
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, invocation.GetLocation(), "Wait()"));
        }
    }

    private static void AnalyzeMemberAccess(SyntaxNodeAnalysisContext context)
    {
        var member = (MemberAccessExpressionSyntax)context.Node;
        if (member.Name.Identifier.Text == "Result" && member.Parent is not InvocationExpressionSyntax)
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, member.GetLocation(), "Result"));
        }
    }
}

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ShutdownPathSuppressor : DiagnosticSuppressor
{
    private static readonly SuppressionDescriptor Descriptor = new(
        "SP1001",
        BlockingWaitAnalyzer.DiagnosticId,
        "Blocking on pending work is intentional while the queue drains at shutdown");

    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions => [Descriptor];

    public override void ReportSuppressions(SuppressionAnalysisContext context)
    {
        foreach (var diagnostic in context.ReportedDiagnostics)
        {
            if (IsShutdownDrain(context, diagnostic))
            {
                context.ReportSuppression(Suppression.Create(Descriptor, diagnostic));
            }
        }
    }

    private static bool IsShutdownDrain(SuppressionAnalysisContext context, Diagnostic diagnostic)
    {
        if (diagnostic.Location.SourceTree is not { } tree)
        {
            return false;
        }

        var root = tree.GetRoot(context.CancellationToken);
        var node = root.FindToken(diagnostic.Location.SourceSpan.Start).Parent;
        var member = node?.AncestorsAndSelf().OfType<MemberAccessExpressionSyntax>().FirstOrDefault();
        if (member is null || member.Name.Identifier.Text is not ("Wait" or "Result"))
        {
            return false;
        }

        var semanticModel = context.GetSemanticModel(tree);
        var enclosing = semanticModel.GetEnclosingSymbol(diagnostic.Location.SourceSpan.Start, context.CancellationToken);
        return enclosing is IMethodSymbol method &&
            method.Name == "DrainForShutdown" &&
            method.ContainingType?.Name == "ReportQueue";
    }
}
