using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace RoslynDeepDive.Companion.Workspaces;

/// <summary>
/// An in-memory workspace and document that the labs can edit. Dispose it when
/// the lab finishes, exactly as a host would release its workspace.
/// </summary>
public sealed class WorkspaceSession : IDisposable
{
    internal WorkspaceSession(AdhocWorkspace workspace, Project project, Document document)
    {
        Workspace = workspace;
        Project = project;
        Document = document;
    }

    public AdhocWorkspace Workspace { get; }

    public Project Project { get; }

    public Document Document { get; }

    public void Dispose()
    {
        Workspace.Dispose();
    }
}

public static class WorkspaceFactory
{
    public static WorkspaceSession Create(
        [StringSyntax("C#")] string source,
        string projectName = "CompanionDemo",
        string documentName = "Demo.cs")
    {
        var workspace = new AdhocWorkspace();
        var project = workspace
            .AddProject(projectName, LanguageNames.CSharp)
            .AddMetadataReferences(Basic.Reference.Assemblies.Net110.References.All)
            .WithCompilationOptions(new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        var document = project.AddDocument(documentName, SourceText.From(source));
        return new WorkspaceSession(workspace, document.Project, document);
    }
}
