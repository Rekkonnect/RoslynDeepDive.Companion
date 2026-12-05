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

LessonConsole.Header("CodeRefactoringProvider: offer a shape, not a correction");

//lang=C#
var source = """
using System.Collections.Generic;
using System.Linq;

public static class Filter
{
    public static IEnumerable<int> Positive(IEnumerable<int> values)
    {
        return values.Where(value =>
        {
            return value > 0;
        });
    }
}
""";

LessonConsole.Section("The source");
LessonConsole.Code(source.Trim());

using var session = WorkspaceFactory.Create(source, "RefactoringDemo", "Filter.cs");
var root = await session.Document.GetSyntaxRootAsync();
if (root is null)
{
    return;
}

var lambda = root.DescendantNodes().OfType<LambdaExpressionSyntax>().First();
var actions = new List<CodeAction>();
var context = new CodeRefactoringContext(
    session.Document,
    lambda.Span,
    action => actions.Add(action),
    CancellationToken.None);

await new ExpressionBodyLambdaRefactoringProvider().ComputeRefactoringsAsync(context);

LessonConsole.Section("The refactoring");
LessonConsole.Result("actions", actions.Count);
LessonConsole.Result("document changed while registering", (await session.Document.GetTextAsync()).ToString() != source);
if (actions.Count > 0)
{
    var fixedText = await CodeActionRunner.ApplyFirstTextAsync(session.Document, actions[0]);
    LessonConsole.Result("refactored member", MethodShape(fixedText));
}

//lang=C#
var multiStatement = """
using System.Collections.Generic;
using System.Linq;

public static class Filter
{
    public static IEnumerable<int> Positive(IEnumerable<int> values)
    {
        return values.Where(value =>
        {
            var kept = value > 0;
            return kept;
        });
    }
}
""";

using var blockedSession = WorkspaceFactory.Create(multiStatement, "RefactoringDemo", "Filter.cs");
var blockedRoot = await blockedSession.Document.GetSyntaxRootAsync();
var blockedLambda = blockedRoot!.DescendantNodes().OfType<LambdaExpressionSyntax>().First();
var blockedActions = new List<CodeAction>();
await new ExpressionBodyLambdaRefactoringProvider().ComputeRefactoringsAsync(new CodeRefactoringContext(
    blockedSession.Document,
    blockedLambda.Span,
    action => blockedActions.Add(action),
    CancellationToken.None));

LessonConsole.Section("The pattern guard");
LessonConsole.Result("actions for a two-statement block", blockedActions.Count);
LessonConsole.Note("The action is lazy: its delegate runs when the IDE applies or previews it.");
LessonConsole.Note("The refactoring fires on valid code and never consults a diagnostic.");

static string MethodShape(string text)
{
    var method = CSharpSyntaxTree.ParseText(text).GetRoot()
        .DescendantNodes()
        .OfType<MethodDeclarationSyntax>()
        .First();
    return string.Join(" ", method.ToString().Split((char[]?)null, System.StringSplitOptions.RemoveEmptyEntries));
}

public sealed class ExpressionBodyLambdaRefactoringProvider : CodeRefactoringProvider
{
    public override async Task ComputeRefactoringsAsync(CodeRefactoringContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        var lambda = root.FindToken(context.Span.Start).Parent?
            .AncestorsAndSelf()
            .OfType<LambdaExpressionSyntax>()
            .FirstOrDefault();
        if (lambda?.Block is not { Statements.Count: 1 } block ||
            block.Statements[0] is not ReturnStatementSyntax { Expression: { } expression })
        {
            return;
        }

        context.RegisterRefactoring(
            CodeAction.Create(
                title: "Use an expression body",
                createChangedDocument: cancellationToken =>
                    ReplaceAsync(context.Document, lambda, expression, cancellationToken),
                equivalenceKey: "UseExpressionBodyLambda"));
    }

    private static async Task<Document> ReplaceAsync(
        Document document,
        LambdaExpressionSyntax lambda,
        ExpressionSyntax expression,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var replacement = lambda.WithBody(expression.WithoutTrivia());
        return document.WithSyntaxRoot(root.ReplaceNode(lambda, replacement));
    }
}




