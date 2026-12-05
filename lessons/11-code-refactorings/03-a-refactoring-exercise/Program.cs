using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeRefactorings;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("A refactoring exercise: merge two nested conditions");

//lang=C#
var source = """
public static class PermissionGate
{
    public static void Check(bool signedIn, bool verified)
    {
        if (signedIn)
        {
            if (verified)
            {
                Grant();
            }
        }
    }

    private static void Grant() { }
}
""";

LessonConsole.Section("The source");
LessonConsole.Code(source.Trim());

var (actionCount, refactored) = await RefactorAsync(source);
LessonConsole.Section("The refactoring");
LessonConsole.Result("actions", actionCount);
if (actionCount > 0)
{
    LessonConsole.Result("refactored member", MethodShape(refactored));
}

//lang=C#
var innerElse = """
public static class PermissionGate
{
    public static void Check(bool signedIn, bool verified)
    {
        if (signedIn)
        {
            if (verified)
            {
                Grant();
            }
            else
            {
                Deny();
            }
        }
    }

    private static void Grant() { }

    private static void Deny() { }
}
""";

//lang=C#
var siblingStatement = """
public static class PermissionGate
{
    public static void Check(bool signedIn, bool verified)
    {
        if (signedIn)
        {
            Log();
            if (verified)
            {
                Grant();
            }
        }
    }

    private static void Log() { }

    private static void Grant() { }
}
""";

var (innerElseActions, _) = await RefactorAsync(innerElse);
var (siblingActions, _) = await RefactorAsync(siblingStatement);

LessonConsole.Section("The pattern guards");
LessonConsole.Result("inner if has an else", innerElseActions + " action(s)");
LessonConsole.Result("outer block has another statement", siblingActions + " action(s)");
LessonConsole.Note("The merged condition uses &&; the body is the inner if's body.");
LessonConsole.Note("A branch that owns an else is not equivalent, so the provider registers nothing.");

static async Task<(int ActionCount, string Text)> RefactorAsync(string source)
{
    using var session = WorkspaceFactory.Create(source, "MergeIfDemo", "PermissionGate.cs");
    var root = await session.Document.GetSyntaxRootAsync();
    var outerIf = root!.DescendantNodes().OfType<IfStatementSyntax>().First();

    var actions = new List<CodeAction>();
    var context = new CodeRefactoringContext(
        session.Document,
        outerIf.Span,
        action => actions.Add(action),
        CancellationToken.None);
    await new NestedIfMergeRefactoringProvider().ComputeRefactoringsAsync(context);

    if (actions.Count == 0)
    {
        return (0, source);
    }

    var fixedText = await CodeActionRunner.ApplyFirstTextAsync(session.Document, actions[0]);
    return (actions.Count, fixedText);
}

static string MethodShape(string text)
{
    var method = CSharpSyntaxTree.ParseText(text).GetRoot()
        .DescendantNodes()
        .OfType<MethodDeclarationSyntax>()
        .First();
    return string.Join(" ", method.ToString().Split((char[]?)null, System.StringSplitOptions.RemoveEmptyEntries));
}

public sealed class NestedIfMergeRefactoringProvider : CodeRefactoringProvider
{
    public override async Task ComputeRefactoringsAsync(CodeRefactoringContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        var outerIf = root.FindToken(context.Span.Start).Parent?
            .AncestorsAndSelf()
            .OfType<IfStatementSyntax>()
            .FirstOrDefault();
        if (outerIf is null ||
            outerIf.Else is not null ||
            outerIf.Statement is not BlockSyntax { Statements.Count: 1 } block ||
            block.Statements[0] is not IfStatementSyntax innerIf ||
            innerIf.Else is not null)
        {
            return;
        }

        context.RegisterRefactoring(
            CodeAction.Create(
                title: "Merge the nested condition",
                createChangedDocument: cancellationToken =>
                    MergeAsync(context.Document, outerIf, innerIf, cancellationToken),
                equivalenceKey: "MergeNestedIf"));
    }

    private static async Task<Document> MergeAsync(
        Document document,
        IfStatementSyntax outerIf,
        IfStatementSyntax innerIf,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var condition = SyntaxFactory.BinaryExpression(
                SyntaxKind.LogicalAndExpression,
                Wrap(outerIf.Condition),
                Wrap(innerIf.Condition))
            .WithTriviaFrom(outerIf.Condition);
        var merged = outerIf
            .WithCondition(condition)
            .WithStatement(innerIf.Statement);

        return document.WithSyntaxRoot(root.ReplaceNode(outerIf, merged));
    }

    private static ExpressionSyntax Wrap(ExpressionSyntax condition) =>
        condition is BinaryExpressionSyntax or ConditionalExpressionSyntax or AssignmentExpressionSyntax
            ? SyntaxFactory.ParenthesizedExpression(condition.WithoutTrivia())
            : condition.WithoutTrivia();
}
