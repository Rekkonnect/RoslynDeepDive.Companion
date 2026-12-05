using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("Fix all and equivalence keys: one key selects the shape of the fix");

//lang=C#
var source = """
public static class Metrics
{
    public static string Summarize()
    {
        var count = 3;
        var label = "rows";
        var enabled = true;
        return enabled ? count + " " + label : "none";
    }
}
""";

LessonConsole.Section("The source");
LessonConsole.Code(source.Trim());

using var session = WorkspaceFactory.Create(source, "FixAllDemo", "Metrics.cs");
var compilation = await session.Document.Project.GetCompilationAsync();
if (compilation is null)
{
    return;
}

var withAnalyzers = compilation.WithAnalyzers(
    [new ImplicitTypeAnalyzer()],
    new CompilationWithAnalyzersOptions(
        new AnalyzerOptions([]),
        onAnalyzerException: null,
        concurrentAnalysis: false,
        logAnalyzerExecutionTime: false,
        reportSuppressedDiagnostics: false));
var diagnostics = (await withAnalyzers.GetAnalyzerDiagnosticsAsync())
    .OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start)
    .ToImmutableArray();

LessonConsole.Section("The diagnostics");
LessonConsole.Result("reports", diagnostics.Length);
foreach (var diagnostic in diagnostics)
{
    LessonConsole.Bullet(Display.Diagnostic(diagnostic));
}

var provider = new ExplicitTypeCodeFixProvider();
var diagnosticProvider = new DocumentDiagnosticProvider(diagnostics);
var fixAllContext = new FixAllContext(
    session.Document,
    provider,
    FixAllScope.Document,
    ExplicitTypeCodeFixProvider.EquivalenceKey,
    [ImplicitTypeAnalyzer.DiagnosticId],
    diagnosticProvider,
    CancellationToken.None);

var action = await provider.GetFixAllProvider().GetFixAsync(fixAllContext);
LessonConsole.Section("Fix all with the matching key");
LessonConsole.Result("action", action?.Title ?? "none");
if (action is null)
{
    return;
}

var fixedText = await CodeActionRunner.ApplyFirstTextAsync(session.Document, action);
LessonConsole.Result("var declarations before", CountImplicitTypes(source));
LessonConsole.Result("var declarations after", CountImplicitTypes(fixedText));
LessonConsole.Code(fixedText.Trim());

var wrongKeyContext = new FixAllContext(
    session.Document,
    provider,
    FixAllScope.Document,
    "use-explicit-type",
    [ImplicitTypeAnalyzer.DiagnosticId],
    diagnosticProvider,
    CancellationToken.None);
var wrongKeyAction = await provider.GetFixAllProvider().GetFixAsync(wrongKeyContext);

LessonConsole.Section("Fix all with a different key");
LessonConsole.Result("action", wrongKeyAction is null ? "none" : wrongKeyAction.Title);
LessonConsole.Note("The fix-all provider applies only the action whose equivalence key matches.");
LessonConsole.Note("BatchFixer computes each fix from the same solution and merges the text changes.");

static int CountImplicitTypes(string text)
{
    var root = CSharpSyntaxTree.ParseText(text).GetRoot();
    return root.DescendantNodes()
        .OfType<VariableDeclarationSyntax>()
        .Count(declaration => declaration.Type is IdentifierNameSyntax { IsVar: true });
}

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ImplicitTypeAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "LAB4201";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "Prefer an explicit local type",
        "Declare the local with its explicit type instead of 'var'",
        "Style",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeLocalDeclaration, SyntaxKind.LocalDeclarationStatement);
    }

    private static void AnalyzeLocalDeclaration(SyntaxNodeAnalysisContext context)
    {
        var local = (LocalDeclarationStatementSyntax)context.Node;
        if (local.Declaration.Type is IdentifierNameSyntax { IsVar: true } &&
            local.Declaration.Variables.Count == 1 &&
            local.Declaration.Variables[0].Initializer is not null)
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, local.Declaration.Type.GetLocation()));
        }
    }
}

public sealed class ExplicitTypeCodeFixProvider : CodeFixProvider
{
    public const string EquivalenceKey = "UseExplicitType";

    public override ImmutableArray<string> FixableDiagnosticIds => ["LAB4201"];

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null || semanticModel is null)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var declaration = root.FindNode(diagnostic.Location.SourceSpan)
            .AncestorsAndSelf()
            .OfType<VariableDeclarationSyntax>()
            .FirstOrDefault();
        var variable = declaration?.Variables.FirstOrDefault();
        if (declaration is null || variable?.Initializer is null)
        {
            return;
        }

        var type = semanticModel.GetTypeInfo(variable.Initializer.Value, context.CancellationToken).Type;
        if (type is null)
        {
            return;
        }

        var display = type.ToMinimalDisplayString(semanticModel, declaration.Type.SpanStart);
        context.RegisterCodeFix(
            CodeAction.Create(
                title: $"Use explicit type '{display}'",
                createChangedDocument: cancellationToken =>
                    ReplaceTypeAsync(context.Document, declaration, display, cancellationToken),
                equivalenceKey: EquivalenceKey),
            diagnostic);
    }

    private static async Task<Document> ReplaceTypeAsync(
        Document document,
        VariableDeclarationSyntax declaration,
        string display,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var replacement = SyntaxFactory
            .ParseTypeName(display)
            .WithTriviaFrom(declaration.Type);
        return document.WithSyntaxRoot(root.ReplaceNode(declaration.Type, replacement));
    }
}

public sealed class DocumentDiagnosticProvider(ImmutableArray<Diagnostic> diagnostics) : FixAllContext.DiagnosticProvider
{
    private readonly ImmutableArray<Diagnostic> _diagnostics = diagnostics;

    public override Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(
        Document document,
        CancellationToken cancellationToken) =>
        Task.FromResult<IEnumerable<Diagnostic>>(_diagnostics);

    public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(
        Project project,
        CancellationToken cancellationToken) =>
        Task.FromResult<IEnumerable<Diagnostic>>(_diagnostics);

    public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(
        Project project,
        CancellationToken cancellationToken) =>
        Task.FromResult<IEnumerable<Diagnostic>>(_diagnostics);
}
