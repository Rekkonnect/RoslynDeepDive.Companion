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

LessonConsole.Header("From diagnostic to code fix: the framework name becomes the keyword");

//lang=C#
var source = """
public sealed class InvoiceFormatter
{
    public string Format(int count)
    {
        System.String prefix = "Invoice";
        System.Int32 copies = count;
        return prefix + " x" + copies;
    }
}
""";

LessonConsole.Section("The source");
LessonConsole.Code(source.Trim());

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "CodeFixDemo");
var withAnalyzers = compilation.WithAnalyzers(
    [new FrameworkTypeNameAnalyzer()],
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
LessonConsole.Result("reports", diagnostics.Length);
foreach (var diagnostic in diagnostics)
{
    LessonConsole.Bullet(Display.Diagnostic(diagnostic));
}

using var session = WorkspaceFactory.Create(source, "CodeFixDemo", "InvoiceFormatter.cs");
var originalDeclarations = tree.GetRoot().DescendantNodes().OfType<LocalDeclarationStatementSyntax>().ToArray();
var provider = new PredefinedTypeCodeFixProvider();

for (var index = 0; index < diagnostics.Length; index++)
{
    var actions = new List<CodeAction>();
    var context = new CodeFixContext(
        session.Document,
        diagnostics[index],
        (action, _) => actions.Add(action),
        CancellationToken.None);

    await provider.RegisterCodeFixesAsync(context);

    LessonConsole.Section($"Fix {index + 1}: {originalDeclarations[index].Declaration.Type}");
    LessonConsole.Result("actions", actions.Count);
    if (actions.Count == 0)
    {
        continue;
    }

    var before = (await session.Document.GetTextAsync()).ToString();
    LessonConsole.Result("document changed while registering", before != source);

    var fixedText = await CodeActionRunner.ApplyFirstTextAsync(session.Document, actions[0]);
    var fixedDeclaration = CSharpSyntaxTree.ParseText(fixedText).GetRoot()
        .DescendantNodes()
        .OfType<LocalDeclarationStatementSyntax>()
        .ElementAt(index);
    LessonConsole.Bullet($"{originalDeclarations[index]}  ->  {fixedDeclaration}");
}

LessonConsole.Note("Registering an action does not edit the document; applying it does.");
LessonConsole.Note("The replacement keeps the qualified name's leading and trailing trivia.");

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FrameworkTypeNameAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "LAB4001";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "Use the C# keyword for a framework type",
        "'{0}' can be written with a language keyword",
        "Style",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeQualifiedName, SyntaxKind.QualifiedName);
    }

    private static void AnalyzeQualifiedName(SyntaxNodeAnalysisContext context)
    {
        var qualifiedName = (QualifiedNameSyntax)context.Node;
        if (context.SemanticModel.GetSymbolInfo(qualifiedName, context.CancellationToken).Symbol is INamedTypeSymbol type &&
            PredefinedTypeNames.TryGetKeyword(type.SpecialType, out _))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Descriptor,
                qualifiedName.GetLocation(),
                qualifiedName.ToString()));
        }
    }
}

public sealed class PredefinedTypeCodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => ["LAB4001"];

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
        var node = root.FindNode(diagnostic.Location.SourceSpan)
            .AncestorsAndSelf()
            .OfType<QualifiedNameSyntax>()
            .FirstOrDefault();
        if (node is null ||
            semanticModel.GetSymbolInfo(node, context.CancellationToken).Symbol is not INamedTypeSymbol type ||
            !PredefinedTypeNames.TryGetKeyword(type.SpecialType, out var keyword))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: $"Use the '{PredefinedTypeNames.KeywordText(keyword)}' keyword",
                createChangedDocument: cancellationToken =>
                    ReplaceAsync(context.Document, node, keyword, cancellationToken),
                equivalenceKey: "UsePredefinedTypeKeyword"),
            diagnostic);
    }

    private static async Task<Document> ReplaceAsync(
        Document document,
        QualifiedNameSyntax node,
        SyntaxKind keyword,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var replacement = SyntaxFactory
            .PredefinedType(SyntaxFactory.Token(keyword))
            .WithTriviaFrom(node);
        return document.WithSyntaxRoot(root.ReplaceNode(node, replacement));
    }
}

public static class PredefinedTypeNames
{
    public static bool TryGetKeyword(SpecialType specialType, out SyntaxKind keyword)
    {
        keyword = specialType switch
        {
            SpecialType.System_String => SyntaxKind.StringKeyword,
            SpecialType.System_Int32 => SyntaxKind.IntKeyword,
            SpecialType.System_Int64 => SyntaxKind.LongKeyword,
            SpecialType.System_Boolean => SyntaxKind.BoolKeyword,
            SpecialType.System_Double => SyntaxKind.DoubleKeyword,
            SpecialType.System_Decimal => SyntaxKind.DecimalKeyword,
            _ => SyntaxKind.None,
        };
        return keyword != SyntaxKind.None;
    }

    public static string KeywordText(SyntaxKind keyword) =>
        SyntaxFactory.Token(keyword).Text;
}
