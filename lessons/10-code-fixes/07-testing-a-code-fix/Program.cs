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

LessonConsole.Header("Testing a code fix: exact text, positive and negative cases");

//lang=C#
var sourceWithTrue = """
public static class Gate
{
    public static bool Check(bool ready)
    {
        // The flag is already a bool.
        if (ready == true)
        {
            return true;
        }

        return false;
    }
}
""";

//lang=C#
var expectedWithTrue = """
public static class Gate
{
    public static bool Check(bool ready)
    {
        // The flag is already a bool.
        if (ready)
        {
            return true;
        }

        return false;
    }
}
""";

//lang=C#
var sourceWithFalse = """
public static class Gate
{
    public static bool Check(bool ready)
    {
        if (ready == false)
        {
            return true;
        }

        return false;
    }
}
""";

//lang=C#
var expectedWithFalse = """
public static class Gate
{
    public static bool Check(bool ready)
    {
        if (!ready)
        {
            return true;
        }

        return false;
    }
}
""";

//lang=C#
var sourceWithTwoOperands = """
public static class Gate
{
    public static bool Check(bool left, bool right) => left == right;
}
""";

//lang=C#
var sourceAlreadySimple = """
public static class Gate
{
    public static bool Check(bool ready) => ready;
}
""";

var cases = new (string Name, string Source, string Expected, bool ExpectsFix)[]
{
    ("== true becomes the operand", sourceWithTrue, expectedWithTrue, true),
    ("== false negates the operand", sourceWithFalse, expectedWithFalse, true),
    ("different operands are left alone", sourceWithTwoOperands, sourceWithTwoOperands, false),
    ("already simplified is left alone", sourceAlreadySimple, sourceAlreadySimple, false),
};

LessonConsole.Section("Test cases");
var passed = 0;
foreach (var (Name, Source, Expected, ExpectsFix) in cases)
{
    var (Passed, Actual, FixedShape) = await RunCaseAsync(Source, Expected, ExpectsFix);
    if (Passed)
    {
        passed++;
    }

    LessonConsole.Result(Passed ? "PASS" : "FAIL", Name);
    if (Passed && ExpectsFix)
    {
        LessonConsole.Line("       " + FixedShape);
    }

    if (!Passed)
    {
        LessonConsole.Line("       actual:");
        LessonConsole.Line(Actual);
    }
}

LessonConsole.Line();
LessonConsole.Result("summary", $"{passed} passed, {cases.Length - passed} failed");
LessonConsole.Note("The comparison is exact text, with line endings normalized for the report.");
LessonConsole.Note("The negative cases assert that no action was registered, not just that the text is unchanged.");

static string Normalize(string text) => text.Replace("\r\n", "\n");

static async Task<(bool Passed, string Actual, string FixedShape)> RunCaseAsync(
    string source,
    string expected,
    bool expectsFix)
{
    var (compilation, _) = CompilationFactory.CreateWithTree(source, "FixTest");
    var withAnalyzers = compilation.WithAnalyzers(
        [new BooleanLiteralComparisonAnalyzer()],
        new CompilationWithAnalyzersOptions(
            new AnalyzerOptions([]),
            onAnalyzerException: null,
            concurrentAnalysis: false,
            logAnalyzerExecutionTime: false,
            reportSuppressedDiagnostics: false));
    var diagnostics = await withAnalyzers.GetAnalyzerDiagnosticsAsync();

    using var session = WorkspaceFactory.Create(source, "FixTest", "Gate.cs");
    var actions = new List<CodeAction>();
    if (diagnostics.Length > 0)
    {
        var context = new CodeFixContext(
            session.Document,
            diagnostics[0],
            (action, _) => actions.Add(action),
            CancellationToken.None);
        await new BooleanComparisonCodeFixProvider().RegisterCodeFixesAsync(context);
    }

    string actual;
    if (actions.Count == 0)
    {
        actual = source;
    }
    else
    {
        actual = await CodeActionRunner.ApplyFirstTextAsync(session.Document, actions[0]);
    }

    var ifStatement = CSharpSyntaxTree.ParseText(actual).GetRoot()
        .DescendantNodes()
        .OfType<IfStatementSyntax>()
        .FirstOrDefault();
    var shape = ifStatement is null
        ? "no if statement"
        : string.Join(" ", ifStatement.ToString().Split((char[]?)null, System.StringSplitOptions.RemoveEmptyEntries));
    var textMatches = Normalize(actual) == Normalize(expected);
    var actionMatches = expectsFix ? actions.Count > 0 : actions.Count == 0;

    return (textMatches && actionMatches, actual, shape);
}

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BooleanLiteralComparisonAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "LAB4601";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "Compare a boolean with a literal",
        "Comparing a boolean with '{0}' can be simplified",
        "Style",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeBinaryExpression, SyntaxKind.EqualsExpression);
        context.RegisterSyntaxNodeAction(AnalyzeBinaryExpression, SyntaxKind.NotEqualsExpression);
    }

    private static void AnalyzeBinaryExpression(SyntaxNodeAnalysisContext context)
    {
        var binary = (BinaryExpressionSyntax)context.Node;
        if (BooleanComparisonPattern.TryMatch(binary, out var literal, out _))
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, binary.GetLocation(), literal));
        }
    }
}

public static class BooleanComparisonPattern
{
    public static bool TryMatch(
        BinaryExpressionSyntax binary,
        out string literalText,
        out ExpressionSyntax other)
    {
        literalText = string.Empty;
        other = binary.Left;

        if (TryGetLiteral(binary.Left, out var leftValue) && !TryGetLiteral(binary.Right, out _))
        {
            literalText = leftValue ? "true" : "false";
            other = binary.Right;
            return true;
        }

        if (TryGetLiteral(binary.Right, out var rightValue) && !TryGetLiteral(binary.Left, out _))
        {
            literalText = rightValue ? "true" : "false";
            other = binary.Left;
            return true;
        }

        return false;
    }

    public static bool TryGetLiteral(ExpressionSyntax expression, out bool value)
    {
        if (expression.IsKind(SyntaxKind.TrueLiteralExpression))
        {
            value = true;
            return true;
        }

        if (expression.IsKind(SyntaxKind.FalseLiteralExpression))
        {
            value = false;
            return true;
        }

        value = false;
        return false;
    }
}

public sealed class BooleanComparisonCodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => ["LAB4601"];

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var binary = root.FindNode(diagnostic.Location.SourceSpan)
            .AncestorsAndSelf()
            .OfType<BinaryExpressionSyntax>()
            .FirstOrDefault();
        if (binary is null ||
            !BooleanComparisonPattern.TryMatch(binary, out var literalText, out var other))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Simplify the boolean comparison",
                createChangedDocument: cancellationToken =>
                    SimplifyAsync(context.Document, binary, literalText == "true", cancellationToken),
                equivalenceKey: "SimplifyBooleanComparison"),
            diagnostic);
    }

    private static async Task<Document> SimplifyAsync(
        Document document,
        BinaryExpressionSyntax binary,
        bool literalIsTrue,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null || !BooleanComparisonPattern.TryMatch(binary, out _, out var other))
        {
            return document;
        }

        var keepOther = binary.IsKind(SyntaxKind.EqualsExpression) == literalIsTrue;
        var replacement = keepOther ? other.WithoutTrivia() : Negate(other);
        replacement = replacement.WithTriviaFrom(binary);
        return document.WithSyntaxRoot(root.ReplaceNode(binary, replacement));
    }

    private static ExpressionSyntax Negate(ExpressionSyntax expression)
    {
        if (expression is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalNotExpression } not)
        {
            return not.Operand.WithoutTrivia();
        }

        var operand = expression is IdentifierNameSyntax
            or MemberAccessExpressionSyntax
            or InvocationExpressionSyntax
            or ElementAccessExpressionSyntax
            or ParenthesizedExpressionSyntax
            ? expression.WithoutTrivia()
            : SyntaxFactory.ParenthesizedExpression(expression.WithoutTrivia());

        return SyntaxFactory.PrefixUnaryExpression(SyntaxKind.LogicalNotExpression, operand);
    }
}
