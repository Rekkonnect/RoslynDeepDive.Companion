using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CodeRefactorings;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("Refactoring vs code fix: a diagnostic or just a better shape");

//lang=C#
var codeFixSource = """
using System;

public sealed class AuditStamp
{
    public DateTime CreatedAt() => DateTime.Now;
}
""";

//lang=C#
var refactoringSource = """
using System.Collections.Generic;

public static class Buffer
{
    public static List<string> Create() => new List<string>();
}
""";

LessonConsole.Section("Snippet A: the analyzer has something to report");
LessonConsole.Code(codeFixSource.Trim());

var (codeFixCompilation, codeFixTree) = CompilationFactory.CreateWithTree(codeFixSource, "CodeFixSide");
var analyzerReports = await RunAnalyzerAsync(codeFixCompilation);
LessonConsole.Result("analyzer reports", analyzerReports.Length);

using var codeFixSession = WorkspaceFactory.Create(codeFixSource, "CodeFixSide", "AuditStamp.cs");
var fixActions = new List<CodeAction>();
if (analyzerReports.Length > 0)
{
    var context = new CodeFixContext(
        codeFixSession.Document,
        analyzerReports[0],
        (action, _) => fixActions.Add(action),
        CancellationToken.None);
    await new UtcNowCodeFixProvider().RegisterCodeFixesAsync(context);
}

LessonConsole.Result("code fix actions", fixActions.Count);
if (fixActions.Count > 0)
{
    var fixedText = await CodeActionRunner.ApplyFirstTextAsync(codeFixSession.Document, fixActions[0]);
    LessonConsole.Result("fixed member", MethodShape(fixedText));
}

LessonConsole.Section("Snippet B: valid code, no diagnostic");
LessonConsole.Code(refactoringSource.Trim());

var (refactoringCompilation, refactoringTree) = CompilationFactory.CreateWithTree(refactoringSource, "RefactoringSide");
var refactoringReports = await RunAnalyzerAsync(refactoringCompilation);
LessonConsole.Result("analyzer reports", refactoringReports.Length);

using var refactoringSession = WorkspaceFactory.Create(refactoringSource, "RefactoringSide", "Buffer.cs");
var creation = refactoringTree.GetRoot()
    .DescendantNodes()
    .OfType<ObjectCreationExpressionSyntax>()
    .First();
var refactoringActions = new List<CodeAction>();
var refactoringContext = new CodeRefactoringContext(
    refactoringSession.Document,
    creation.Span,
    action => refactoringActions.Add(action),
    CancellationToken.None);
await new CollectionExpressionRefactoringProvider().ComputeRefactoringsAsync(refactoringContext);

LessonConsole.Result("refactoring actions", refactoringActions.Count);
if (refactoringActions.Count > 0)
{
    var refactoredText = await CodeActionRunner.ApplyFirstTextAsync(refactoringSession.Document, refactoringActions[0]);
    LessonConsole.Result("refactored member", MethodShape(refactoredText));
}

LessonConsole.Section("The triggers do not cross over");
var crossActions = new List<CodeAction>();
var crossContext = new CodeRefactoringContext(
    codeFixSession.Document,
    codeFixTree.GetRoot().DescendantNodes().OfType<MemberAccessExpressionSyntax>().First().Span,
    action => crossActions.Add(action),
    CancellationToken.None);
await new CollectionExpressionRefactoringProvider().ComputeRefactoringsAsync(crossContext);
LessonConsole.Result("refactorings on snippet A's caret", crossActions.Count);
LessonConsole.Result("code fixes available on snippet B (no diagnostics)", refactoringReports.Length);

LessonConsole.Note("A code fix is tied to a diagnostic; no diagnostic means no fix.");
LessonConsole.Note("A refactoring is offered on valid code and changes its shape without a diagnostic.");
LessonConsole.Note("Both produce a CodeAction and apply it by returning a changed document.");

static async Task<ImmutableArray<Diagnostic>> RunAnalyzerAsync(Compilation compilation)
{
    var withAnalyzers = compilation.WithAnalyzers(
        [new LocalClockAnalyzer()],
        new CompilationWithAnalyzersOptions(
            new AnalyzerOptions([]),
            onAnalyzerException: null,
            concurrentAnalysis: false,
            logAnalyzerExecutionTime: false,
            reportSuppressedDiagnostics: false));
    return await withAnalyzers.GetAnalyzerDiagnosticsAsync();
}

static string MethodShape(string text)
{
    var method = CSharpSyntaxTree.ParseText(text).GetRoot()
        .DescendantNodes()
        .OfType<MethodDeclarationSyntax>()
        .First();
    return string.Join(" ", method.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LocalClockAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "LAB5001";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "Read the UTC clock",
        "Use DateTime.UtcNow instead of DateTime.Now",
        "Time",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMemberAccess, SyntaxKind.SimpleMemberAccessExpression);
    }

    private static void AnalyzeMemberAccess(SyntaxNodeAnalysisContext context)
    {
        var member = (MemberAccessExpressionSyntax)context.Node;
        if (member.Expression is IdentifierNameSyntax { Identifier.Text: "DateTime" } &&
            member.Name.Identifier.Text == "Now")
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, member.GetLocation()));
        }
    }
}

public sealed class UtcNowCodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => ["LAB5001"];

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var member = root.FindNode(diagnostic.Location.SourceSpan)
            .AncestorsAndSelf()
            .OfType<MemberAccessExpressionSyntax>()
            .FirstOrDefault();
        if (member is null)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Use DateTime.UtcNow",
                createChangedDocument: cancellationToken =>
                    ReplaceAsync(context.Document, member, cancellationToken),
                equivalenceKey: "UseUtcNow"),
            diagnostic);
    }

    private static async Task<Document> ReplaceAsync(
        Document document,
        MemberAccessExpressionSyntax member,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var replacement = SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                member.Expression.WithoutTrivia(),
                SyntaxFactory.IdentifierName("UtcNow"))
            .WithTriviaFrom(member);
        return document.WithSyntaxRoot(root.ReplaceNode(member, replacement));
    }
}

public sealed class CollectionExpressionRefactoringProvider : CodeRefactoringProvider
{
    public override async Task ComputeRefactoringsAsync(CodeRefactoringContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        var creation = root.FindNode(context.Span)
            .AncestorsAndSelf()
            .OfType<ObjectCreationExpressionSyntax>()
            .FirstOrDefault();
        if (creation is null ||
            creation.Type is not GenericNameSyntax { Identifier.Text: "List", TypeArgumentList.Arguments.Count: 1 } ||
            creation.ArgumentList?.Arguments.Count != 0 ||
            creation.Initializer is not null)
        {
            return;
        }

        context.RegisterRefactoring(
            CodeAction.Create(
                title: "Use a collection expression",
                createChangedDocument: cancellationToken =>
                    ReplaceAsync(context.Document, creation, cancellationToken),
                equivalenceKey: "UseCollectionExpression"));
    }

    private static async Task<Document> ReplaceAsync(
        Document document,
        ObjectCreationExpressionSyntax creation,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var collection = SyntaxFactory
            .CollectionExpression(SyntaxFactory.SeparatedList<CollectionElementSyntax>())
            .WithTriviaFrom(creation);
        return document.WithSyntaxRoot(root.ReplaceNode(creation, collection));
    }
}
