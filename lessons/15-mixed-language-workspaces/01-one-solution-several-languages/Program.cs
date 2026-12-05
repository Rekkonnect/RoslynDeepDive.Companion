using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("One solution, several projects: a language boundary");

//lang=C#
var contractSource = """
namespace Billing.Contracts
{
    public sealed class Invoice
    {
        public Invoice(decimal amount) => Amount = amount;

        public decimal Amount { get; }
    }
}
""";

//lang=C#
var appSource = """
using Billing.Contracts;

namespace Billing.App
{
    public static class Checkout
    {
        public static decimal Total(Invoice invoice) => invoice.Amount;
    }
}
""";

using var session = WorkspaceFactory.Create(contractSource, "Billing.Contracts", "Invoice.cs");
var workspace = session.Workspace;
var contractProject = session.Project;
var appProjectId = ProjectId.CreateNewId("Billing.App");

var solution = session.Project.Solution
    .AddProject(appProjectId, "Billing.App", "Billing.App", LanguageNames.CSharp)
    .WithProjectCompilationOptions(
        appProjectId,
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
    .AddMetadataReferences(appProjectId, Basic.Reference.Assemblies.Net110.References.All)
    .AddProjectReference(appProjectId, new ProjectReference(contractProject.Id))
    .AddDocument(
        DocumentId.CreateNewId(appProjectId, "Checkout.cs"),
        "Checkout.cs",
        SourceText.From(appSource),
        filePath: "Checkout.cs");

if (!workspace.TryApplyChanges(solution))
{
    throw new InvalidOperationException("The workspace rejected the new project.");
}

var contracts = workspace.CurrentSolution.GetProject(contractProject.Id)
    ?? throw new InvalidOperationException("The contract project disappeared.");
var app = workspace.CurrentSolution.GetProject(appProjectId)
    ?? throw new InvalidOperationException("The app project disappeared.");
var contractCompilation = await contracts.GetCompilationAsync()
    ?? throw new InvalidOperationException("The contract project did not compile.");
var appCompilation = await app.GetCompilationAsync()
    ?? throw new InvalidOperationException("The app project did not compile.");

LessonConsole.Section("Projects in the workspace");
LessonConsole.Result("contracts language", contracts.Language);
LessonConsole.Result("contracts documents", contracts.Documents.Count());
LessonConsole.Result("contracts assembly", contracts.AssemblyName);
LessonConsole.Result("app language", app.Language);
LessonConsole.Result("C# language name", LanguageNames.CSharp);
LessonConsole.Result("Visual Basic language name", LanguageNames.VisualBasic);
LessonConsole.Result("app project references", app.ProjectReferences.Count());
LessonConsole.Result("contracts errors", contractCompilation.GetDiagnostics().Count(d => d.Severity == DiagnosticSeverity.Error));

LessonConsole.Section("The referenced type has two views");
var libraryType = contractCompilation.GetTypeByMetadataName("Billing.Contracts.Invoice");
var consumerType = appCompilation.GetTypeByMetadataName("Billing.Contracts.Invoice");
LessonConsole.Result("library view", libraryType is null ? "missing" : Display.Symbol(libraryType));
LessonConsole.Result("consumer view", consumerType is null ? "missing" : Display.Symbol(consumerType));
LessonConsole.Result(
    "same symbol instance",
    SymbolEqualityComparer.Default.Equals(libraryType, consumerType));

LessonConsole.Note("Roslyn does not mix languages inside one compilation.");
LessonConsole.Note("A Visual Basic project would be another project with its own compiler and output.");
LessonConsole.Note("This repo references only the C# compiler, so the second project here is C#.");
LessonConsole.Note("The project reference is the same boundary a VB project would cross.");
LessonConsole.Note("A workspace project reference can reuse the referenced compilation's symbols.");
LessonConsole.Note("The next lab emits an image and shows the separate symbol graph a package creates.");
