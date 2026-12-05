using System;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("From source text to a syntax tree: reading a build plan");

//lang=C#
const string planSource = """
using System;
using System.Collections.Generic;

namespace BuildPlanner;

public sealed class Plan
{
    public IReadOnlyList<string> Steps { get; } = new List<string>();

    public void Add(string step)
    {
        Steps.Add(step);
    }

    public sealed class Step
    {
        public string Name { get; init; } = "";
    }
}
""";

var tree = CompilationFactory.Parse(planSource);
var root = (CompilationUnitSyntax)tree.GetRoot();

LessonConsole.Section("The root");
LessonConsole.Result("kind", root.Kind());
LessonConsole.Result("length", tree.Length);
LessonConsole.Result("round-trips to the source", root.ToFullString() == planSource);

LessonConsole.Section("What the parser found");
LessonConsole.Result("usings", root.DescendantNodes().OfType<UsingDirectiveSyntax>().Count());
LessonConsole.Result("class declarations", root.DescendantNodes().OfType<ClassDeclarationSyntax>().Count());
LessonConsole.Result("method declarations", root.DescendantNodes().OfType<MethodDeclarationSyntax>().Count());
LessonConsole.Result("property declarations", root.DescendantNodes().OfType<PropertyDeclarationSyntax>().Count());
foreach (var member in root.Members)
{
    LessonConsole.Bullet(member.Kind().ToString());
}

LessonConsole.Section("A fragment that is still being typed");
//lang=C#
const string incomplete = """
class Draft
{
    void Finish(
}
""";
var brokenTree = CompilationFactory.Parse(incomplete);
var brokenRoot = brokenTree.GetRoot();
var brokenDiagnostics = brokenTree.GetDiagnostics().ToArray();
LessonConsole.Result("root kind", brokenRoot.Kind());
LessonConsole.Result("method nodes", brokenRoot.DescendantNodes().OfType<MethodDeclarationSyntax>().Count());
LessonConsole.Result("parse diagnostics", brokenDiagnostics.Length);
LessonConsole.Result("first diagnostic", brokenDiagnostics.Length == 0 ? "none" : brokenDiagnostics[0].Id);
LessonConsole.Note("Parsing returns a usable tree even when the text is incomplete; that is what keeps an editor responsive.");
