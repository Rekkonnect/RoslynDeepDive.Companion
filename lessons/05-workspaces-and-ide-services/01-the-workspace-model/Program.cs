using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("The workspace model: a solution is a value, the workspace is live state");

//lang=C#
var source = """
namespace Scratchpad;

public static class Greeting
{
    public static string For(string name) => $"Hello, {name}";
}
""";

using var session = WorkspaceFactory.Create(source, "Scratchpad", "Greeting.cs");
var workspace = session.Workspace;
workspace.TryApplyChanges(session.Project.Solution);
var original = workspace.CurrentSolution;
var projectId = session.Project.Id;

LessonConsole.Section("The current snapshot");
LessonConsole.Result("projects", original.ProjectIds.Count);
LessonConsole.Result("documents", original.GetProject(projectId)!.Documents.Count());
LessonConsole.Result("document name", session.Document.Name);

LessonConsole.Section("An edit that has not been applied");
var pending = original.AddDocument(
    DocumentId.CreateNewId(projectId),
    "Notes.cs",
    SourceText.From("namespace Scratchpad; public static class Notes { }"));
LessonConsole.Result("pending solution documents", pending.GetProject(projectId)!.Documents.Count());
LessonConsole.Result("workspace documents", workspace.CurrentSolution.GetProject(projectId)!.Documents.Count());
LessonConsole.Result("same solution object", ReferenceEquals(original, pending));

LessonConsole.Section("Apply the pending solution");
LessonConsole.Result("TryApplyChanges", workspace.TryApplyChanges(pending));
var appliedProject = workspace.CurrentSolution.GetProject(projectId)!;
LessonConsole.Result("workspace documents", appliedProject.Documents.Count());
foreach (var document in appliedProject.Documents.OrderBy(document => document.Name, StringComparer.Ordinal))
{
    LessonConsole.Bullet(document.Name);
}

LessonConsole.Note("AddDocument returned a new solution; the workspace changed only when TryApplyChanges received it.");
