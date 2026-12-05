using System;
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
using Microsoft.CodeAnalysis.Text;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("A custom fix-all provider: annotate the targets, rewrite once");

//lang=C#
const string streamsSource = """
public static class StreamRunner
{
    public static void Run(System.IDisposable outer, System.IDisposable inner)
    {
        using (outer)
        using (inner)
            Report();
    }

    private static void Report() { }
}
""";

//lang=C#
const string handlesSource = """
public static class HandleRunner
{
    public static void Run(System.IDisposable handle)
    {
        using (handle)
            Report();
    }

    public static void RunBraced(System.IDisposable handle)
    {
        using (handle)
        {
            Report();
        }
    }

    private static void Report() { }
}
""";

using var session = WorkspaceFactory.Create(streamsSource, "CustomFixAllDemo", "Streams.cs");
var project = session.Project;
var streams = session.Document;
var handles = project.AddDocument("Handles.cs", SourceText.From(handlesSource));
project = handles.Project;

var documents = new[]
{
    project.GetDocument(streams.Id)!,
    project.GetDocument(handles.Id)!,
};

var diagnosticsByDocument = ImmutableDictionary.CreateBuilder<DocumentId, ImmutableArray<Diagnostic>>();
foreach (var document in documents)
{
    diagnosticsByDocument[document.Id] = await UsingBodyBraceFixer.GetDiagnosticsAsync(document);
}

LessonConsole.Section("The project");
foreach (var document in documents)
{
    LessonConsole.Result(document.Name, diagnosticsByDocument[document.Id].Length + " diagnostic(s)");
}

var codeFixProvider = new UsingBraceCodeFixProvider();
var diagnosticProvider = new ProjectDiagnosticProvider(diagnosticsByDocument.ToImmutable());
var fixAllContext = new FixAllContext(
    project,
    codeFixProvider,
    FixAllScope.Project,
    UsingBraceCodeFixProvider.EquivalenceKey,
    [UsingBraceCodeFixProvider.DiagnosticId],
    diagnosticProvider,
    CancellationToken.None);

var action = await codeFixProvider.GetFixAllProvider().GetFixAsync(fixAllContext);
LessonConsole.Section("Project-scoped fix all");
LessonConsole.Result("action", action?.Title ?? "none");
if (action is null)
{
    return;
}

var operations = await action.GetOperationsAsync(CancellationToken.None);
var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;

foreach (var document in documents)
{
    var changed = changedSolution.GetDocument(document.Id) ?? document;
    var after = (await changed.GetTextAsync()).ToString();
    LessonConsole.Result(document.Name, "fixed");
    LessonConsole.Line("  " + Normalize(after));
}

LessonConsole.Note("The nested using statements are annotated, then one bottom-up rewriter wraps them.");
LessonConsole.Note("No text changes are merged, so the inner block survives the outer rewrite.");
LessonConsole.Note("Documents are visited in ordinal name order and each one is independent.");

static string Normalize(string text) =>
    string.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

public sealed class UsingBraceCodeFixProvider : CodeFixProvider
{
    public const string DiagnosticId = "LAB4401";
    public const string EquivalenceKey = "AddUsingBodyBraces";

    public static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "Brace using bodies",
        "The body of this using statement should be a block",
        "Style",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<string> FixableDiagnosticIds => [DiagnosticId];

    public override FixAllProvider GetFixAllProvider() => new UsingBraceFixAllProvider();

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = context.Diagnostics[0];
        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Add braces around the using body",
                createChangedDocument: async cancellationToken =>
                    await UsingBodyBraceFixer
                        .FixDocumentAsync(context.Document, [diagnostic], cancellationToken)
                        .ConfigureAwait(false) ?? context.Document,
                equivalenceKey: EquivalenceKey),
            diagnostic);
    }
}

public static class UsingBodyBraceFixer
{
    private const string TargetKind = "UsingBodyTarget";
    private static readonly SyntaxAnnotation Target = new(TargetKind);

    public static async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync(Document document)
    {
        var root = await document.GetSyntaxRootAsync().ConfigureAwait(false);
        if (root is null)
        {
            return [];
        }

        return [.. root.DescendantNodes()
            .OfType<UsingStatementSyntax>()
            .Where(statement => statement.Statement is not BlockSyntax)
            .Select(statement => Diagnostic.Create(
                UsingBraceCodeFixProvider.Descriptor,
                statement.UsingKeyword.GetLocation()))];
    }

    public static async Task<Document?> FixDocumentAsync(
        Document document,
        IEnumerable<Diagnostic> diagnostics,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return null;
        }

        var targets = diagnostics
            .Select(diagnostic => root.FindNode(diagnostic.Location.SourceSpan)
                .AncestorsAndSelf()
                .OfType<UsingStatementSyntax>()
                .FirstOrDefault())
            .OfType<UsingStatementSyntax>()
            .Where(statement => statement.Statement is not BlockSyntax)
            .Distinct()
            .ToArray();
        if (targets.Length == 0)
        {
            return null;
        }

        var trackedRoot = root.ReplaceNodes(
            targets,
            (_, rewritten) => rewritten.WithAdditionalAnnotations(Target));
        var fixedRoot = new UsingBodyBraceRewriter().Visit(trackedRoot);
        return fixedRoot is null ? null : document.WithSyntaxRoot(fixedRoot);
    }

    private sealed class UsingBodyBraceRewriter : CSharpSyntaxRewriter
    {
        public override SyntaxNode? VisitUsingStatement(UsingStatementSyntax node)
        {
            var rewritten = (UsingStatementSyntax)base.VisitUsingStatement(node)!;
            if (rewritten.HasAnnotations(TargetKind) && rewritten.Statement is not BlockSyntax)
            {
                return rewritten.WithStatement(
                    SyntaxFactory.Block(rewritten.Statement).WithTriviaFrom(rewritten.Statement));
            }

            return rewritten;
        }
    }
}

public sealed class UsingBraceFixAllProvider : FixAllProvider
{
    public override async Task<CodeAction?> GetFixAsync(FixAllContext context)
    {
        var documents = context.Project.Documents
            .OrderBy(document => document.Name, StringComparer.Ordinal)
            .ToArray();
        var changedRoots = new Dictionary<DocumentId, SyntaxNode>();

        foreach (var document in documents)
        {
            var diagnostics = await context.GetDocumentDiagnosticsAsync(document).ConfigureAwait(false);
            if (diagnostics.IsEmpty)
            {
                continue;
            }

            var fixedDocument = await UsingBodyBraceFixer
                .FixDocumentAsync(document, diagnostics, context.CancellationToken)
                .ConfigureAwait(false);
            if (fixedDocument is null)
            {
                continue;
            }

            var root = await fixedDocument.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            if (root is not null)
            {
                changedRoots[document.Id] = root;
            }
        }

        if (changedRoots.Count == 0)
        {
            return null;
        }

        return CodeAction.Create(
            title: "Add braces around every using body",
            createChangedSolution: _ =>
            {
                var solution = context.Solution;
                foreach (var pair in changedRoots)
                {
                    solution = solution.WithDocumentSyntaxRoot(pair.Key, pair.Value);
                }

                return Task.FromResult(solution);
            },
            equivalenceKey: UsingBraceCodeFixProvider.EquivalenceKey);
    }
}

public sealed class ProjectDiagnosticProvider(ImmutableDictionary<DocumentId, ImmutableArray<Diagnostic>> diagnostics) : FixAllContext.DiagnosticProvider
{
    private readonly ImmutableDictionary<DocumentId, ImmutableArray<Diagnostic>> _diagnostics = diagnostics;

    public override Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(
        Document document,
        CancellationToken cancellationToken) =>
        Task.FromResult(_diagnostics.TryGetValue(document.Id, out var diagnostics)
            ? diagnostics.AsEnumerable()
            : []);

    public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(
        Project project,
        CancellationToken cancellationToken) =>
        Task.FromResult(project.Documents.SelectMany(document =>
            _diagnostics.TryGetValue(document.Id, out var diagnostics)
                ? diagnostics
                : Enumerable.Empty<Diagnostic>()));

    public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(
        Project project,
        CancellationToken cancellationToken) =>
        GetProjectDiagnosticsAsync(project, cancellationToken);
}
