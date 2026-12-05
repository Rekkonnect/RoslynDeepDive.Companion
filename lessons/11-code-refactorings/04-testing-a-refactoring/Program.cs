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

LessonConsole.Header("Testing a refactoring: the selection, the exact text, the negative case");

//lang=C#
var source = """
using System.Threading.Tasks;

public sealed class DataLoader
{
    public async Task<string> LoadAsync()
    {
        // Keep the caller's context out of the library.
        var text = await ReadAsync();
        return text;
    }

    private static Task<string> ReadAsync() => Task.FromResult("payload");
}
""";

//lang=C#
var expected = """
using System.Threading.Tasks;

public sealed class DataLoader
{
    public async Task<string> LoadAsync()
    {
        // Keep the caller's context out of the library.
        var text = await ReadAsync().ConfigureAwait(false);
        return text;
    }

    private static Task<string> ReadAsync() => Task.FromResult("payload");
}
""";

//lang=C#
var alreadyConfigured = """
using System.Threading.Tasks;

public sealed class DataLoader
{
    public async Task<string> LoadAsync()
    {
        var text = await ReadAsync().ConfigureAwait(false);
        return text;
    }

    private static Task<string> ReadAsync() => Task.FromResult("payload");
}
""";

LessonConsole.Section("Test cases");
var passed = 0;
var results = new[]
{
    await RunCaseAsync("await without ConfigureAwait gets the suffix", source, expected, expectsAction: true),
    await RunCaseAsync("an existing ConfigureAwait is left alone", alreadyConfigured, alreadyConfigured, expectsAction: false),
};

foreach (var (Passed, Name, Actual, AwaitShape) in results)
{
    if (Passed)
    {
        passed++;
    }

    LessonConsole.Result(Passed ? "PASS" : "FAIL", Name);
    LessonConsole.Line("       " + AwaitShape);
    if (!Passed)
    {
        LessonConsole.Line("       actual:");
        LessonConsole.Line(Actual);
    }
}

LessonConsole.Line();
LessonConsole.Result("summary", $"{passed} passed, {results.Length - passed} failed");
LessonConsole.Note("The test marks the selection at the caret and compares the whole changed text.");
LessonConsole.Note("The negative case asserts that the provider registered no action at all.");

static string Normalize(string text) => text.Replace("\r\n", "\n");

static async Task<(bool Passed, string Name, string Actual, string AwaitShape)> RunCaseAsync(
    string name,
    string source,
    string expected,
    bool expectsAction)
{
    using var session = WorkspaceFactory.Create(source, "RefactoringTest", "DataLoader.cs");
    var root = await session.Document.GetSyntaxRootAsync();
    var awaitExpression = root!.DescendantNodes().OfType<AwaitExpressionSyntax>().First();

    var actions = new List<CodeAction>();
    await new ConfigureAwaitRefactoringProvider().ComputeRefactoringsAsync(new CodeRefactoringContext(
        session.Document,
        awaitExpression.Span,
        action => actions.Add(action),
        CancellationToken.None));

    var actual = actions.Count == 0
        ? source
        : await CodeActionRunner.ApplyFirstTextAsync(session.Document, actions[0]);

    var shape = actions.Count == 0
        ? "no action"
        : Shape(actual);
    var textMatches = Normalize(actual) == Normalize(expected);
    var actionMatches = expectsAction ? actions.Count > 0 : actions.Count == 0;
    return (textMatches && actionMatches, name, actual, shape);
}

static string Shape(string text)
{
    var awaitExpression = CSharpSyntaxTree.ParseText(text).GetRoot()
        .DescendantNodes()
        .OfType<AwaitExpressionSyntax>()
        .First();
    return string.Join(" ", ("await " + awaitExpression.Expression).Split((char[]?)null, System.StringSplitOptions.RemoveEmptyEntries));
}

public sealed class ConfigureAwaitRefactoringProvider : CodeRefactoringProvider
{
    public override async Task ComputeRefactoringsAsync(CodeRefactoringContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        var awaitExpression = root.FindToken(context.Span.Start).Parent?
            .AncestorsAndSelf()
            .OfType<AwaitExpressionSyntax>()
            .FirstOrDefault();
        if (awaitExpression is null || IsConfigureAwait(awaitExpression.Expression))
        {
            return;
        }

        context.RegisterRefactoring(
            CodeAction.Create(
                title: "Add ConfigureAwait(false)",
                createChangedDocument: cancellationToken =>
                    AddConfigureAwaitAsync(context.Document, awaitExpression, cancellationToken),
                equivalenceKey: "AddConfigureAwaitFalse"));
    }

    private static bool IsConfigureAwait(ExpressionSyntax expression) =>
        expression is InvocationExpressionSyntax
        {
            Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "ConfigureAwait" },
        };

    private static async Task<Document> AddConfigureAwaitAsync(
        Document document,
        AwaitExpressionSyntax awaitExpression,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var configured = SyntaxFactory.InvocationExpression(
                SyntaxFactory.MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    awaitExpression.Expression.WithoutTrivia(),
                    SyntaxFactory.IdentifierName("ConfigureAwait")),
                SyntaxFactory.ArgumentList(SyntaxFactory.SingletonSeparatedList(
                    SyntaxFactory.Argument(
                        SyntaxFactory.LiteralExpression(SyntaxKind.FalseLiteralExpression)))))
            .WithTriviaFrom(awaitExpression.Expression);
        var replacement = awaitExpression.WithExpression(configured);

        return document.WithSyntaxRoot(root.ReplaceNode(awaitExpression, replacement));
    }
}
