using System;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.Rename;
using Microsoft.CodeAnalysis.Text;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("Renamer: one symbol, every binding");

//lang=C#
var invoice = """
namespace Billing;

public class Invoice
{
    public decimal Total { get; init; }
}
""";

//lang=C#
var billing = """
namespace Billing;

public class BillingService
{
    // Invoice is the document type.
    public Invoice Load() => new Invoice { Total = 10m };

    public string Label() => "Invoice";
}
""";

using var session = WorkspaceFactory.Create(invoice, "RenamerDemo", "Invoice.cs");
var workspace = session.Workspace;
workspace.TryApplyChanges(session.Project.Solution);
var projectId = session.Project.Id;
var solution = workspace.CurrentSolution.AddDocument(
    DocumentId.CreateNewId(projectId),
    "Billing.cs",
    SourceText.From(billing));
workspace.TryApplyChanges(solution);

var original = workspace.CurrentSolution;
var documents = original.GetProject(projectId)!.Documents
    .OrderBy(document => document.Name, StringComparer.Ordinal)
    .ToList();
var invoiceDocument = documents.Single(document => document.Name == "Invoice.cs");
var invoiceRoot = await invoiceDocument.GetSyntaxRootAsync();
var invoiceDeclaration = invoiceRoot!.DescendantNodes()
    .OfType<ClassDeclarationSyntax>()
    .Single(declaration => declaration.Identifier.ValueText == "Invoice");

var symbol = await SymbolFinder.FindSymbolAtPositionAsync(
    invoiceDocument,
    invoiceDeclaration.Identifier.SpanStart,
    CancellationToken.None);

LessonConsole.Result("bound symbol", symbol?.ToDisplayString() ?? "none");

var options = new SymbolRenameOptions(RenameInStrings: true, RenameInComments: true);
var renamed = await Renamer.RenameSymbolAsync(
    original,
    symbol!,
    options,
    "Statement",
    CancellationToken.None);
workspace.TryApplyChanges(renamed);

LessonConsole.Section("Documents after the rename");
foreach (var document in documents)
{
    var before = (await document.GetTextAsync()).ToString();
    var after = (await renamed.GetDocument(document.Id)!.GetTextAsync()).ToString();
    LessonConsole.Result(document.Name, before == after ? "unchanged" : "changed");
}

LessonConsole.Section("Billing.cs after the rename");
LessonConsole.Code((await renamed.GetDocument(documents.Single(document => document.Name == "Billing.cs").Id)!.GetTextAsync()).ToString());

LessonConsole.Result("new name", "Statement");
LessonConsole.Note("The comment and the string changed because RenameInComments and RenameInStrings were enabled.");
