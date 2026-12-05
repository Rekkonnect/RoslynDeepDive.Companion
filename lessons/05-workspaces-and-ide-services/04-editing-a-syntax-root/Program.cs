using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("Editing a syntax root: remove, replace and insert in one batch");

//lang=C#
var source = """
namespace Jobs;

public sealed class Worker
{
    private bool _started = false;

    public void Run()
    {
        // TODO: implement the worker
    }

    public int RetryCount() => 0;
}
""";

using var session = WorkspaceFactory.Create(source, "WorkerDemo", "Worker.cs");
var root = (CompilationUnitSyntax)(await session.Document.GetSyntaxRootAsync())!;
var editor = new SyntaxEditor(root, session.Workspace.Services);

var classDeclaration = root.DescendantNodes().OfType<ClassDeclarationSyntax>().Single();
var field = classDeclaration.Members.OfType<FieldDeclarationSyntax>()
    .Single(declaration => declaration.Declaration.Variables.Any(variable => variable.Identifier.Text == "_started"));
var run = classDeclaration.Members.OfType<MethodDeclarationSyntax>()
    .Single(method => method.Identifier.Text == "Run");
var retry = classDeclaration.Members.OfType<MethodDeclarationSyntax>()
    .Single(method => method.Identifier.Text == "RetryCount");

var replacement = SyntaxFactory.ParseMemberDeclaration("""
public void Run()
{
    System.Console.WriteLine("worker running");
}
""")!;
var stop = SyntaxFactory.ParseMemberDeclaration("public void Stop() { }")!;

editor.RemoveNode(field);
editor.ReplaceNode(run, replacement);
editor.InsertAfter(retry, stop);

var changedRoot = editor.GetChangedRoot();
var methods = changedRoot.DescendantNodes().OfType<MethodDeclarationSyntax>()
    .Select(method => method.Identifier.Text)
    .ToList();

LessonConsole.Section("The changed class");
LessonConsole.Result("methods", string.Join(", ", methods));
LessonConsole.Result("legacy field", changedRoot.ToFullString().Contains("_started", StringComparison.Ordinal) ? "kept" : "removed");
LessonConsole.Result("TODO marker", changedRoot.ToFullString().Contains("TODO", StringComparison.Ordinal) ? "kept" : "removed");

LessonConsole.Section("The replacement body");
var changedRun = changedRoot.DescendantNodes().OfType<MethodDeclarationSyntax>()
    .Single(method => method.Identifier.Text == "Run");
LessonConsole.Code(changedRun.NormalizeWhitespace(eol: "\n").ToFullString());

LessonConsole.Note("All three edits refer to original nodes; RetryCount was an anchor that survived the batch.");
