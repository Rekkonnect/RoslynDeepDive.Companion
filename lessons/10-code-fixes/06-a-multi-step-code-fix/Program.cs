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

LessonConsole.Header("A multi-step code fix: rewrite the whole boolean return");

//lang=C#
var source = """
public static class AccessRules
{
    public static bool CanEdit(int role)
    {
        if (role >= 2)
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    public static bool IsDenied(bool suspended)
    {
        if (suspended)
        {
            return false;
        }
        else
        {
            return true;
        }
    }
}
""";

LessonConsole.Section("The source");
LessonConsole.Code(source.Trim());

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "MultiStepDemo");
var withAnalyzers = compilation.WithAnalyzers(
    [new BooleanReturnAnalyzer()],
    new CompilationWithAnalyzersOptions(
        new AnalyzerOptions([]),
        onAnalyzerException: null,
        concurrentAnalysis: false,
        logAnalyzerExecutionTime: false,
        reportSuppressedDiagnostics: false));
var diagnostics = (await withAnalyzers.GetAnalyzerDiagnosticsAsync())
    .OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start)
    .ToArray();

LessonConsole.Section("The diagnostics");
LessonConsole.Result("reports", diagnostics.Length);
foreach (var diagnostic in diagnostics)
{
    LessonConsole.Bullet(Display.Diagnostic(diagnostic));
}

using var session = WorkspaceFactory.Create(source, "MultiStepDemo", "AccessRules.cs");
var provider = new BooleanReturnCodeFixProvider();
var methods = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().ToArray();

for (var index = 0; index < diagnostics.Length; index++)
{
    var actions = new List<CodeAction>();
    var context = new CodeFixContext(
        session.Document,
        diagnostics[index],
        (action, _) => actions.Add(action),
        CancellationToken.None);

    await provider.RegisterCodeFixesAsync(context);
    if (actions.Count == 0)
    {
        LessonConsole.Result(methods[index].Identifier.Text, "no-fix");
        continue;
    }

    var fixedText = await CodeActionRunner.ApplyFirstTextAsync(session.Document, actions[0]);
    var fixedMethod = CSharpSyntaxTree.ParseText(fixedText).GetRoot()
        .DescendantNodes()
        .OfType<MethodDeclarationSyntax>()
        .ElementAt(index);
    LessonConsole.Section(methods[index].Identifier.Text);
    LessonConsole.Line("  " + Normalize(fixedMethod.ToString()));
}

LessonConsole.Note("The fix replaces one if statement: condition, both returns and the branch structure.");
LessonConsole.Note("The replacement return statement keeps the if statement's leading and trailing trivia.");

static string Normalize(string text) =>
    string.Join(" ", text.Split((char[]?)null, System.StringSplitOptions.RemoveEmptyEntries));

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BooleanReturnAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "LAB4501";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "Return the condition directly",
        "The if/else returns boolean literals and can be one return statement",
        "Style",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeIfStatement, SyntaxKind.IfStatement);
    }

    private static void AnalyzeIfStatement(SyntaxNodeAnalysisContext context)
    {
        var ifStatement = (IfStatementSyntax)context.Node;
        if (BooleanReturnPattern.TryMatch(ifStatement, out _, out _))
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, ifStatement.IfKeyword.GetLocation()));
        }
    }
}

public static class BooleanReturnPattern
{
    public static bool TryMatch(IfStatementSyntax ifStatement, out bool whenTrue, out bool whenFalse)
    {
        whenTrue = false;
        whenFalse = false;

        return ifStatement.Else is not null &&
            TryGetLiteral(ifStatement.Statement, out whenTrue) &&
            TryGetLiteral(ifStatement.Else.Statement, out whenFalse) &&
            whenTrue != whenFalse;
    }

    private static bool TryGetLiteral(StatementSyntax statement, out bool value)
    {
        ReturnStatementSyntax? returnStatement = statement as ReturnStatementSyntax;
        if (statement is BlockSyntax { Statements.Count: 1 } block)
        {
            returnStatement = block.Statements[0] as ReturnStatementSyntax;
        }

        if (returnStatement?.Expression is LiteralExpressionSyntax literal &&
            literal.IsKind(SyntaxKind.TrueLiteralExpression))
        {
            value = true;
            return true;
        }

        if (returnStatement?.Expression is LiteralExpressionSyntax falseLiteral &&
            falseLiteral.IsKind(SyntaxKind.FalseLiteralExpression))
        {
            value = false;
            return true;
        }

        value = false;
        return false;
    }
}

public sealed class BooleanReturnCodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => ["LAB4501"];

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var ifStatement = root.FindNode(diagnostic.Location.SourceSpan)
            .AncestorsAndSelf()
            .OfType<IfStatementSyntax>()
            .FirstOrDefault();
        if (ifStatement is null || !BooleanReturnPattern.TryMatch(ifStatement, out var whenTrue, out _))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Return the condition directly",
                createChangedDocument: cancellationToken =>
                    SimplifyAsync(context.Document, ifStatement, whenTrue, cancellationToken),
                equivalenceKey: "SimplifyBooleanReturn"),
            diagnostic);
    }

    private static async Task<Document> SimplifyAsync(
        Document document,
        IfStatementSyntax ifStatement,
        bool whenTrue,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var expression = whenTrue
            ? ifStatement.Condition.WithoutTrivia()
            : Negate(ifStatement.Condition);
        var replacement = SyntaxFactory
            .ReturnStatement(expression)
            .WithTriviaFrom(ifStatement);

        return document.WithSyntaxRoot(root.ReplaceNode(ifStatement, replacement));
    }

    private static ExpressionSyntax Negate(ExpressionSyntax condition)
    {
        if (condition is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalNotExpression } not)
        {
            return not.Operand.WithoutTrivia();
        }

        var operand = condition is IdentifierNameSyntax
            or MemberAccessExpressionSyntax
            or InvocationExpressionSyntax
            or ElementAccessExpressionSyntax
            or ParenthesizedExpressionSyntax
            or LiteralExpressionSyntax
            or ThisExpressionSyntax
            or BaseExpressionSyntax
            ? condition.WithoutTrivia()
            : SyntaxFactory.ParenthesizedExpression(condition.WithoutTrivia());

        return SyntaxFactory.PrefixUnaryExpression(SyntaxKind.LogicalNotExpression, operand);
    }
}
