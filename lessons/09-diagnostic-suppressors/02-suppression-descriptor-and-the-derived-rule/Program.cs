using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("SuppressionDescriptor and the derived rule");

//lang=C#
var source = """
public class DocumentRenderer
{
    /// <summary>Draws the document.</summary>
    public virtual void Render() { }
}

public sealed class PdfRenderer : DocumentRenderer
{
    public override void Render() { }
}

public sealed class ReportPrinter
{
    public void Print() { }
}

public sealed class TelemetryCollector
{
    public void RecalculateQuarterlyProjectionTotals() { }
}

public sealed class LegacyExport
{
    [System.Obsolete("Use CsvExport")]
    public void Export() { }
}
""";

LessonConsole.Section("The source");
LessonConsole.Code(source.Trim());

var suppressor = new ApiDocumentationSuppressor();
LessonConsole.Section("The suppressor's descriptors");
foreach (var descriptor in suppressor.SupportedSuppressions)
{
    LessonConsole.Bullet($"{descriptor.Id} suppresses {descriptor.SuppressedDiagnosticId}");
    LessonConsole.Bullet($"justification: {descriptor.Justification}");
}

var compilation = CompilationFactory.Create(source, "DerivedRuleDemo");

LessonConsole.Section("Reports without the suppressor");
var analyzerOnly = await RunAsync(compilation, new ApiSurfaceAnalyzer());
LessonConsole.Result("reports", analyzerOnly.Length);
foreach (var group in analyzerOnly.GroupBy(diagnostic => diagnostic.Id).OrderBy(group => group.Key, System.StringComparer.Ordinal))
{
    LessonConsole.Bullet($"{group.Key}: {group.Count()}");
}

LessonConsole.Section("Reports with the suppressor");
var withSuppressor = await RunAsync(compilation, new ApiSurfaceAnalyzer(), suppressor);
var remaining = withSuppressor.Where(diagnostic => !diagnostic.IsSuppressed).ToArray();
var suppressed = withSuppressor.Where(diagnostic => diagnostic.IsSuppressed).ToArray();

LessonConsole.Result("offered to the suppressor", suppressor.Offered);
LessonConsole.Result("suppressed", suppressed.Length);
foreach (var group in remaining.GroupBy(diagnostic => diagnostic.Id).OrderBy(group => group.Key, System.StringComparer.Ordinal))
{
    LessonConsole.Bullet($"{group.Key}: {group.Count()} remaining");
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
            $"recorded: {suppression.Descriptor.Id} suppresses {suppression.Descriptor.SuppressedDiagnosticId} at {Display.Location(diagnostic.Location)}");
    }
}

LessonConsole.Note("LAB2102 has no descriptor, and LAB2103 is an Error, so neither is offered.");
LessonConsole.Note("The suppressor's rule is derived: an override inherits the documentation contract.");
LessonConsole.Note("The overridden base method is found through the semantic model, not the syntax alone.");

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
public sealed class ApiSurfaceAnalyzer : DiagnosticAnalyzer
{
    public const string MissingDocumentationId = "LAB2101";
    public const string LongNameId = "LAB2102";
    public const string ObsoletePublicApiId = "LAB2103";

    private static readonly DiagnosticDescriptor MissingDocumentation = new(
        MissingDocumentationId,
        "Public method is undocumented",
        "Public method '{0}' has no documentation comment",
        "Documentation",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor LongName = new(
        LongNameId,
        "Public method name is long",
        "Public method name '{0}' is longer than 25 characters",
        "Naming",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ObsoletePublicApi = new(
        ObsoletePublicApiId,
        "Public API is obsolete",
        "Obsolete public API '{0}' must not grow new callers",
        "Documentation",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [MissingDocumentation, LongName, ObsoletePublicApi];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
    }

    private static void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var method = (MethodDeclarationSyntax)context.Node;
        if (!method.Modifiers.Any(SyntaxKind.PublicKeyword))
        {
            return;
        }

        if (!HasDocumentation(method))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                MissingDocumentation,
                method.Identifier.GetLocation(),
                method.Identifier.Text));
        }

        if (method.Identifier.Text.Length > 25)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                LongName,
                method.Identifier.GetLocation(),
                method.Identifier.Text));
        }

        var isObsolete = method.AttributeLists
            .SelectMany(list => list.Attributes)
            .Any(attribute => attribute.Name.ToString() is "Obsolete" or "ObsoleteAttribute" or "System.Obsolete" or "System.ObsoleteAttribute");
        if (isObsolete)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                ObsoletePublicApi,
                method.Identifier.GetLocation(),
                method.Identifier.Text));
        }
    }

    private static bool HasDocumentation(MethodDeclarationSyntax method) =>
        method.GetLeadingTrivia().Any(trivia => trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia));
}

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ApiDocumentationSuppressor : DiagnosticSuppressor
{
    private static readonly SuppressionDescriptor InheritedDocumentation = new(
        "SP2101",
        ApiSurfaceAnalyzer.MissingDocumentationId,
        "An override inherits the documentation contract from its base declaration");

    private static readonly SuppressionDescriptor UnusedDescriptor = new(
        "SP2199",
        "LAB2199",
        "Declared so the descriptor list can include a suppression that matches no report");

    private static readonly SuppressionDescriptor ErrorDescriptor = new(
        "SP2103",
        ApiSurfaceAnalyzer.ObsoletePublicApiId,
        "Kept to show that Error diagnostics are never offered to suppressors");

    public int Offered { get; private set; }

    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions =>
        [InheritedDocumentation, UnusedDescriptor, ErrorDescriptor];

    public override void ReportSuppressions(SuppressionAnalysisContext context)
    {
        foreach (var diagnostic in context.ReportedDiagnostics)
        {
            Offered++;

            if (diagnostic.Id != InheritedDocumentation.SuppressedDiagnosticId ||
                diagnostic.Location.SourceTree is not { } tree)
            {
                continue;
            }

            var root = tree.GetRoot(context.CancellationToken);
            var method = root.FindToken(diagnostic.Location.SourceSpan.Start).Parent?
                .AncestorsAndSelf()
                .OfType<MethodDeclarationSyntax>()
                .FirstOrDefault();
            if (method is null)
            {
                continue;
            }

            var semanticModel = context.GetSemanticModel(tree);
            if (semanticModel.GetDeclaredSymbol(method, context.CancellationToken) is IMethodSymbol { OverriddenMethod: not null })
            {
                context.ReportSuppression(Suppression.Create(InheritedDocumentation, diagnostic));
            }
        }
    }
}
