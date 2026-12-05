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

LessonConsole.Header("Document-based fix all: one pass over each document");

//lang=C#
const string inventorySource = """
public class InventoryStore
{
}
""";

//lang=C#
const string pricingSource = """
public class PriceCalculator
{
}

public class DiscountRules
{
}
""";

//lang=C#
const string contractsSource = """
public interface IOrder
{
}
""";

using var session = WorkspaceFactory.Create(inventorySource, "DocumentFixAllDemo", "Inventory.cs");
var project = session.Project;
var inventory = session.Document;
var pricing = project.AddDocument("Pricing.cs", SourceText.From(pricingSource));
project = pricing.Project;
var contracts = project.AddDocument("Contracts.cs", SourceText.From(contractsSource));
project = contracts.Project;

var documents = new[]
{
    project.GetDocument(inventory.Id)!,
    project.GetDocument(pricing.Id)!,
    project.GetDocument(contracts.Id)!,
};

var descriptor = SealedClassCodeFixProvider.Descriptor;
var diagnosticsByDocument = ImmutableDictionary.CreateBuilder<DocumentId, ImmutableArray<Diagnostic>>();
foreach (var document in documents)
{
    var root = await document.GetSyntaxRootAsync();
    var diagnostics = root is null
        ? []
        : root.DescendantNodes()
            .OfType<ClassDeclarationSyntax>()
            .Where(IsCandidate)
            .Select(classDeclaration => Diagnostic.Create(descriptor, classDeclaration.Identifier.GetLocation()))
            .ToImmutableArray();
    diagnosticsByDocument[document.Id] = diagnostics;
}

LessonConsole.Section("The project");
foreach (var document in documents)
{
    LessonConsole.Result(document.Name, diagnosticsByDocument[document.Id].Length + " diagnostic(s)");
}

var codeFixProvider = new SealedClassCodeFixProvider();
var diagnosticProvider = new ProjectDiagnosticProvider(diagnosticsByDocument.ToImmutable());
var fixAllContext = new FixAllContext(
    project,
    codeFixProvider,
    FixAllScope.Project,
    SealedClassCodeFixProvider.EquivalenceKey,
    [SealedClassCodeFixProvider.DiagnosticId],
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
    var before = (await document.GetTextAsync()).ToString();
    var after = (await changed.GetTextAsync()).ToString();
    LessonConsole.Result(document.Name, before == after ? "unchanged" : "changed");
    LessonConsole.Line("  " + Normalize(after));
}

LessonConsole.Note("The base class buckets diagnostics by document and calls FixAllAsync once per document.");
LessonConsole.Note("A document with no diagnostics returns null and is left unchanged.");

static bool IsCandidate(ClassDeclarationSyntax declaration) =>
    !declaration.Modifiers.Any(SyntaxKind.SealedKeyword) &&
    !declaration.Modifiers.Any(SyntaxKind.StaticKeyword) &&
    !declaration.Modifiers.Any(SyntaxKind.AbstractKeyword);

static string Normalize(string text) =>
    string.Join(" ", text.Split((char[]?)null, System.StringSplitOptions.RemoveEmptyEntries));

public sealed class SealedClassCodeFixProvider : CodeFixProvider
{
    public const string DiagnosticId = "LAB4301";
    public const string EquivalenceKey = "SealClass";

    public static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "Seal classes that are not designed for inheritance",
        "Class '{0}' should be sealed",
        "Design",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<string> FixableDiagnosticIds => [DiagnosticId];

    public override FixAllProvider GetFixAllProvider() => new SealedClassDocumentFixAllProvider();

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var declaration = root.FindNode(diagnostic.Location.SourceSpan)
            .AncestorsAndSelf()
            .OfType<ClassDeclarationSyntax>()
            .FirstOrDefault();
        if (declaration is null)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Seal the class",
                createChangedDocument: cancellationToken =>
                    SealAsync(context.Document, declaration, cancellationToken),
                equivalenceKey: EquivalenceKey),
            diagnostic);
    }

    private static async Task<Document> SealAsync(
        Document document,
        ClassDeclarationSyntax declaration,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        return root is null
            ? document
            : document.WithSyntaxRoot(root.ReplaceNode(declaration, AddSealed(declaration)));
    }

    internal static ClassDeclarationSyntax AddSealed(ClassDeclarationSyntax declaration)
    {
        if (declaration.Modifiers.Any(SyntaxKind.SealedKeyword))
        {
            return declaration;
        }

        var sealedKeyword = SyntaxFactory
            .Token(SyntaxKind.SealedKeyword)
            .WithTrailingTrivia(SyntaxFactory.Space);
        return declaration.AddModifiers(sealedKeyword);
    }
}

public sealed class SealedClassDocumentFixAllProvider : DocumentBasedFixAllProvider
{
    protected override async Task<Document?> FixAllAsync(
        FixAllContext fixAllContext,
        Document document,
        ImmutableArray<Diagnostic> diagnostics)
    {
        var root = await document.GetSyntaxRootAsync(fixAllContext.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return null;
        }

        var declarations = diagnostics
            .Select(diagnostic => root.FindNode(diagnostic.Location.SourceSpan)
                .AncestorsAndSelf()
                .OfType<ClassDeclarationSyntax>()
                .FirstOrDefault())
            .OfType<ClassDeclarationSyntax>()
            .Where(declaration => !declaration.Modifiers.Any(SyntaxKind.SealedKeyword))
            .Distinct()
            .ToArray();

        if (declarations.Length == 0)
        {
            return null;
        }

        var newRoot = root.ReplaceNodes(
            declarations,
            (original, _) => SealedClassCodeFixProvider.AddSealed(original));
        return document.WithSyntaxRoot(newRoot);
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
