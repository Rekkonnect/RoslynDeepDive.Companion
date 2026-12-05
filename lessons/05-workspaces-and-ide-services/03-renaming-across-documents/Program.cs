using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Text;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("The solution editor: one expression, one shared method");

//lang=C#
var shared = """
public static class Shared
{
}
""";

//lang=C#
var orders = """
class Orders
{
    decimal Tax(decimal subtotal) => subtotal * 0.2m;
}
""";

//lang=C#
var reports = """
class Reports
{
    decimal Tax(decimal subtotal) => subtotal * 0.2m;
}
""";

const string ExpressionText = "subtotal * 0.2m";

using var session = WorkspaceFactory.Create(shared, "CrossDocumentDemo", "Shared.cs");
var workspace = session.Workspace;
workspace.TryApplyChanges(session.Project.Solution);
var projectId = session.Project.Id;
var solution = workspace.CurrentSolution
    .AddDocument(DocumentId.CreateNewId(projectId), "Orders.cs", SourceText.From(orders))
    .AddDocument(DocumentId.CreateNewId(projectId), "Reports.cs", SourceText.From(reports));
workspace.TryApplyChanges(solution);

var original = workspace.CurrentSolution;
var documents = original.GetProject(projectId)!.Documents
    .OrderBy(document => document.Name, StringComparer.Ordinal)
    .ToList();
var sharedDocument = documents.Single(document => document.Name == "Shared.cs");
var editor = new SolutionEditor(original);

var sharedRoot = await sharedDocument.GetSyntaxRootAsync();
var sharedClass = sharedRoot!.DescendantNodes()
    .OfType<ClassDeclarationSyntax>()
    .Single(declaration => declaration.Identifier.ValueText == "Shared");
var method = SyntaxFactory.MethodDeclaration(
        SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.DecimalKeyword)),
        "CalculateTax")
    .AddModifiers(SyntaxFactory.Token(SyntaxKind.PublicKeyword), SyntaxFactory.Token(SyntaxKind.StaticKeyword))
    .AddParameterListParameters(
        SyntaxFactory.Parameter(SyntaxFactory.Identifier("subtotal"))
            .WithType(SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.DecimalKeyword))))
    .WithExpressionBody(SyntaxFactory.ArrowExpressionClause(SyntaxFactory.ParseExpression(ExpressionText)))
    .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken));

var sharedEditor = await editor.GetDocumentEditorAsync(sharedDocument.Id);
sharedEditor.ReplaceNode(sharedClass, sharedClass.AddMembers(method));

var replacements = 0;
foreach (var document in documents.Where(document => document.Name != "Shared.cs"))
{
    var root = await document.GetSyntaxRootAsync();
    var matches = root!.DescendantNodes()
        .OfType<ExpressionSyntax>()
        .Where(expression => expression.ToString() == ExpressionText)
        .ToList();
    if (matches.Count == 0)
    {
        continue;
    }

    var documentEditor = await editor.GetDocumentEditorAsync(document.Id);
    foreach (var match in matches)
    {
        documentEditor.ReplaceNode(match, BuildInvocation().WithTriviaFrom(match));
        replacements++;
    }
}

var changed = editor.GetChangedSolution();
foreach (var document in documents)
{
    changed = (await Formatter.FormatAsync(changed.GetDocument(document.Id)!)).Project.Solution;
}

workspace.TryApplyChanges(changed);

LessonConsole.Section("The shared method");
var changedShared = changed.GetDocument(sharedDocument.Id)!;
LessonConsole.Code((await changedShared.GetTextAsync()).ToString());

LessonConsole.Section("Documents after the edit");
foreach (var document in documents)
{
    var originalText = (await document.GetTextAsync()).ToString();
    var changedText = (await changed.GetDocument(document.Id)!.GetTextAsync()).ToString();
    LessonConsole.Result(document.Name, originalText == changedText ? "unchanged" : "changed");
}

LessonConsole.Result("replacements", replacements);
LessonConsole.Note("One SolutionEditor added the method and replaced every occurrence; the original solution stayed untouched.");

static InvocationExpressionSyntax BuildInvocation()
{
    return SyntaxFactory.InvocationExpression(
        SyntaxFactory.MemberAccessExpression(
            SyntaxKind.SimpleMemberAccessExpression,
            SyntaxFactory.IdentifierName("Shared"),
            SyntaxFactory.IdentifierName("CalculateTax")),
        SyntaxFactory.ArgumentList(
            SyntaxFactory.SingletonSeparatedList(
                SyntaxFactory.Argument(SyntaxFactory.IdentifierName("subtotal")))));
}
