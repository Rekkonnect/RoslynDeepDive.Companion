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

LessonConsole.Header("Code actions and document edits: one node, one changed document");

//lang=C#
var source = """
public static class Weekdays
{
    // Display order, not calendar order.
    private static readonly string[] Names = new string[] { "Mon", "Tue", "Wed" };

    public static string[] All => Names;
}
""";

LessonConsole.Section("The source");
LessonConsole.Code(source.Trim());

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "DocumentEditDemo");
var withAnalyzers = compilation.WithAnalyzers(
    [new ExplicitArrayAnalyzer()],
    new CompilationWithAnalyzersOptions(
        new AnalyzerOptions([]),
        onAnalyzerException: null,
        concurrentAnalysis: false,
        logAnalyzerExecutionTime: false,
        reportSuppressedDiagnostics: false));
var diagnostics = (await withAnalyzers.GetAnalyzerDiagnosticsAsync())
    .OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start)
    .ToArray();

LessonConsole.Section("The diagnostic");
foreach (var diagnostic in diagnostics)
{
    LessonConsole.Bullet(Display.Diagnostic(diagnostic));
}

using var session = WorkspaceFactory.Create(source, "DocumentEditDemo", "Weekdays.cs");
var actions = new List<CodeAction>();
var context = new CodeFixContext(
    session.Document,
    diagnostics[0],
    (action, _) => actions.Add(action),
    CancellationToken.None);

await new CollectionExpressionCodeFixProvider().RegisterCodeFixesAsync(context);
LessonConsole.Section("The action");
LessonConsole.Result("actions", actions.Count);
LessonConsole.Result(
    "document unchanged while registering",
    (await session.Document.GetTextAsync()).ToString() == source);

var fixedText = await CodeActionRunner.ApplyFirstTextAsync(session.Document, actions[0]);
var fixedField = CSharpSyntaxTree.ParseText(fixedText).GetRoot()
    .DescendantNodes()
    .OfType<FieldDeclarationSyntax>()
    .Single();

LessonConsole.Section("The changed document");
LessonConsole.Result("comment preserved", fixedText.Contains("// Display order, not calendar order."));
LessonConsole.Result("field", fixedField.ToString());
LessonConsole.Note("The fix replaced one syntax node and returned document.WithSyntaxRoot(...).");
LessonConsole.Note("Leading and trailing trivia moved to the new collection expression.");

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ExplicitArrayAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "LAB4101";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "Prefer a collection expression",
        "Replace the explicit array creation with a collection expression",
        "Style",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeArrayCreation, SyntaxKind.ArrayCreationExpression);
    }

    private static void AnalyzeArrayCreation(SyntaxNodeAnalysisContext context)
    {
        var creation = (ArrayCreationExpressionSyntax)context.Node;
        if (creation.Initializer is { Expressions.Count: > 0 })
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, creation.GetLocation()));
        }
    }
}

public sealed class CollectionExpressionCodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => ["LAB4101"];

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var creation = root.FindNode(diagnostic.Location.SourceSpan)
            .AncestorsAndSelf()
            .OfType<ArrayCreationExpressionSyntax>()
            .FirstOrDefault();
        if (creation?.Initializer is null || creation.Initializer.Expressions.Count == 0)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Use a collection expression",
                createChangedDocument: cancellationToken =>
                    ReplaceAsync(context.Document, creation, cancellationToken),
                equivalenceKey: "UseCollectionExpression"),
            diagnostic);
    }

    private static async Task<Document> ReplaceAsync(
        Document document,
        ArrayCreationExpressionSyntax creation,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null || creation.Initializer is null)
        {
            return document;
        }

        var elements = SyntaxFactory.SeparatedList<CollectionElementSyntax>(
            creation.Initializer.Expressions.Select(expression =>
                SyntaxFactory.ExpressionElement(expression.WithoutTrivia())),
            creation.Initializer.Expressions.GetSeparators());
        var collection = SyntaxFactory
            .CollectionExpression(elements)
            .WithTriviaFrom(creation);

        return document.WithSyntaxRoot(root.ReplaceNode(creation, collection));
    }
}
