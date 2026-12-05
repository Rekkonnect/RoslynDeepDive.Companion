using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.CodeAnalysis.Text;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("Editing every declaration: hiding a legacy partial type");

//lang=C#
var partOne = """
namespace Legacy;

public partial class LegacyClock
{
    public int Hour => 0;
}
""";

//lang=C#
var partTwo = """
namespace Legacy;

public partial class LegacyClock
{
    public int Minute => 0;
}
""";

//lang=C#
var notes = """
namespace Legacy;

public static class ClockNotes
{
    public const string Message = "legacy";
}
""";

using var session = WorkspaceFactory.Create(partOne, "SymbolEditorDemo", "LegacyClock.Part1.cs");
var workspace = session.Workspace;
workspace.TryApplyChanges(session.Project.Solution);
var projectId = session.Project.Id;
var solution = workspace.CurrentSolution;
solution = solution.AddDocument(DocumentId.CreateNewId(projectId), "LegacyClock.Part2.cs", SourceText.From(partTwo));
solution = solution.AddDocument(DocumentId.CreateNewId(projectId), "ClockNotes.cs", SourceText.From(notes));
workspace.TryApplyChanges(solution);

var project = workspace.CurrentSolution.GetProject(projectId)!;
var compilation = await project.GetCompilationAsync();
var symbol = compilation!.GetTypeByMetadataName("Legacy.LegacyClock");
if (symbol is null)
{
    LessonConsole.Result("type", "none");
    return;
}

var editor = SymbolEditor.Create(workspace.CurrentSolution);
await editor.EditAllDeclarationsAsync(symbol, (documentEditor, declaration) =>
{
    var generator = documentEditor.Generator;
    var argument = generator.AttributeArgument(
        SyntaxFactory.ParseExpression("System.ComponentModel.EditorBrowsableState.Never"));
    var attribute = generator.Attribute(
        "System.ComponentModel.EditorBrowsable",
        [argument]);
    documentEditor.ReplaceNode(declaration, generator.AddAttributes(declaration, attribute));
});

workspace.TryApplyChanges(editor.ChangedSolution);

LessonConsole.Section("EditorBrowsable attributes per document");
var changedProject = workspace.CurrentSolution.GetProject(projectId)!;
foreach (var document in changedProject.Documents.OrderBy(document => document.Name, StringComparer.Ordinal))
{
    var root = await document.GetSyntaxRootAsync();
    var count = root!.DescendantNodes().OfType<AttributeSyntax>()
        .Count(attribute => attribute.Name.ToString().Contains("EditorBrowsable", StringComparison.Ordinal));
    LessonConsole.Result(document.Name, count);
}

LessonConsole.Note("The symbol came from the compilation; EditAllDeclarationsAsync found both partial declarations.");
