using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("Razor and generated sources: following #line back to the view");

var view = """
<h1>Dashboard</h1>
<p>Total due: @Model.TotalDue</p>
""";

//lang=C#
var generated = """
public sealed class DashboardModel
{
    public decimal Total { get; set; }
}

public static class DashboardView
{
    public static string Render(DashboardModel model)
    {
#line 2 "Dashboard.cshtml"
        return $"<p>Total due: {model.TotalDue}</p>";
#line default
    }
}
""";

using var session = WorkspaceFactory.Create(view, "Storefront.Views", "Dashboard.cshtml");
var workspaceTree = await session.Document.GetSyntaxTreeAsync();
var workspaceErrors = workspaceTree?.GetDiagnostics()
    .Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error) ?? 0;

LessonConsole.Section("A .cshtml file added as a C# document");
LessonConsole.Result("project language", session.Project.Language);
LessonConsole.Result("document name", session.Document.Name);
LessonConsole.Result("syntax errors", workspaceErrors);
LessonConsole.Note("The project parses the document with its own language, not as Razor.");

var (compilation, _) = CompilationFactory.CreateWithTree(generated, "Storefront.Views.Generated");
var errors = compilation.GetDiagnostics()
    .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
    .ToList();

LessonConsole.Section("Generated C# with a line directive");
LessonConsole.Result("compiler errors", errors.Count);

foreach (var diagnostic in errors)
{
    var physical = diagnostic.Location.GetLineSpan();
    var mapped = diagnostic.Location.GetMappedLineSpan();
    LessonConsole.Result(
        diagnostic.Id,
        $"{mapped.Path}:{mapped.StartLinePosition.Line + 1}:{mapped.StartLinePosition.Character + 1}");
    LessonConsole.Result("generated location", $"{physical.StartLinePosition.Line + 1}:{physical.StartLinePosition.Character + 1}");
    LessonConsole.Note(diagnostic.GetMessage());
}

LessonConsole.Note("The compiler reads generated C#, but the diagnostic points at the view line.");
LessonConsole.Note("A real Razor build writes this generated document; here the lab writes it by hand.");
