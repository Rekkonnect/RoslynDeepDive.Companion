using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("The Roslyn tooling landscape: where each tool runs");

var tools = new (string Name, string RunsWhen, string Produces)[]
{
    ("Diagnostic analyzer", "during compilation", "diagnostics"),
    ("Diagnostic suppressor", "during compilation", "removed diagnostics"),
    ("Source generator", "during compilation", "additional source"),
    ("Code fix", "when the IDE applies it", "a changed document"),
    ("Code refactoring", "when the IDE applies it", "an equivalent shape"),
    ("Standalone tool", "when your program runs it", "whatever it is built for"),
    ("IDE service", "when the editor asks", "classification, navigation, info"),
};

LessonConsole.Section("The map");
foreach (var (Name, RunsWhen, Produces) in tools)
{
    LessonConsole.Bullet($"{Name}: {RunsWhen} -> {Produces}");
}

//lang=C#
var source = """
using System;

public static class PriceFormatter
{
    public static string Format(decimal amount) => amount.ToString("0.00");
}
""";

var tree = CompilationFactory.Parse(source);
var compilation = CompilationFactory.Create(source, "LandscapeDemo");
var errors = compilation.GetDiagnostics().Count(d => d.Severity == DiagnosticSeverity.Error);

LessonConsole.Section("The shared base");
LessonConsole.Result("syntax root", tree.GetRoot().Kind());
LessonConsole.Result("compilation errors", errors);
LessonConsole.Result("assembly name", compilation.AssemblyName);
LessonConsole.Note("Every tool above sits on these two layers: syntax and semantics.");
LessonConsole.Note("The per-chapter labs show each category with a runnable, common use case.");

LessonConsole.Section("Where to go next");
LessonConsole.Bullet("Analyzers and generators start in chapters 7 and 12.");
LessonConsole.Bullet("Code fixes and refactorings start in chapters 10 and 11.");
LessonConsole.Bullet("Workspace and IDE-service labs start in chapters 5 and 6.");
