using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("Solutions, projects and documents: a project reference gap");

//lang=C#
var appSource = """
namespace Shop;

public static class Checkout
{
    public static decimal Total(decimal subtotal) => Pricing.WithTax(subtotal);
}
""";

//lang=C#
var pricingSource = """
namespace Shop;

public static class Pricing
{
    public static decimal WithTax(decimal amount) => amount * 1.2m;
}
""";

using var session = WorkspaceFactory.Create(appSource, "App", "Checkout.cs");
var workspace = session.Workspace;
workspace.TryApplyChanges(session.Project.Solution);
var appId = session.Project.Id;

var solution = workspace.CurrentSolution;
var pricingProject = solution
    .AddProject("Pricing", "Pricing", LanguageNames.CSharp)
    .AddMetadataReferences(session.Project.MetadataReferences);
var pricingDocument = pricingProject.AddDocument("Pricing.cs", SourceText.From(pricingSource));
workspace.TryApplyChanges(pricingDocument.Project.Solution);

var app = workspace.CurrentSolution.GetProject(appId)!;
var before = await app.GetCompilationAsync();
var errorsBefore = before!.GetDiagnostics()
    .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
    .ToList();

LessonConsole.Section("Before the project reference");
LessonConsole.Result("errors", errorsBefore.Count);
foreach (var error in errorsBefore)
{
    LessonConsole.Bullet(Display.Diagnostic(error));
}

var withReference = workspace.CurrentSolution.AddProjectReference(
    appId,
    new ProjectReference(pricingDocument.Project.Id));
workspace.TryApplyChanges(withReference);

LessonConsole.Section("After adding the ProjectReference");
app = workspace.CurrentSolution.GetProject(appId)!;
var after = await app.GetCompilationAsync();
var errorsAfter = after!.GetDiagnostics()
    .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
    .ToList();
LessonConsole.Result("errors", errorsAfter.Count);
LessonConsole.Result("project references", app.ProjectReferences.Count());

LessonConsole.Note("Being in one solution is not enough: a ProjectReference is what lets Checkout see Pricing.");
