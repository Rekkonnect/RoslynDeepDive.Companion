using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("Identifiers that change meaning across languages");

var visualBasicNames = new[]
{
    "[Module]",
    "Class",
    "class",
    "Order",
    "order",
    "var",
    "Await",
    "value",
    "Value",
    "[Namespace]",
};

LessonConsole.Section("Visual Basic spelling to C# spelling");
var ported = new List<(string Source, string Plain, string CSharp)>();
foreach (var name in visualBasicNames)
{
    var plain = StripBrackets(name);
    var csharp = ToCSharpSpelling(plain);
    ported.Add((name, plain, csharp));
    LessonConsole.Result(name, csharp);
}

LessonConsole.Section("Case-insensitive collisions in Visual Basic");
var collisions = ported
    .GroupBy(entry => entry.Plain, StringComparer.OrdinalIgnoreCase)
    .Where(group => group.Select(entry => entry.Plain).Distinct(StringComparer.Ordinal).Count() > 1)
    .Select(group => string.Join(" / ", group.Select(entry => entry.Source)));

foreach (var collision in collisions)
{
    LessonConsole.Bullet(collision);
}

LessonConsole.Section("The generated C# parses cleanly");
var members = string.Join(
    "\n",
    ported.Select(entry => $"    public int {entry.CSharp} {{ get; set; }}"));
var generated = $"public sealed class PortedNames\n{{\n{members}\n}}\n";
using var session = WorkspaceFactory.Create(generated, "PortedNames", "PortedNames.cs");
var tree = await session.Document.GetSyntaxTreeAsync();
var syntaxErrors = tree?.GetDiagnostics()
    .Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error) ?? 0;

LessonConsole.Result("members", ported.Count);
LessonConsole.Result("syntax errors", syntaxErrors);
LessonConsole.Note("Only a reserved C# keyword needs @; contextual keywords such as var do not.");
LessonConsole.Note("Visual Basic ignores case, so Order and order are one name there and two in C#.");

static string StripBrackets(string name) =>
    name.Length >= 2 && name[0] == '[' && name[^1] == ']'
        ? name[1..^1]
        : name;

static string ToCSharpSpelling(string name) =>
    SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None
        ? "@" + name
        : name;
