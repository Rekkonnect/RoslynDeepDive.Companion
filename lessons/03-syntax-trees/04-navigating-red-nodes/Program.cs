using System;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Navigating red nodes: what is under the caret?");

//lang=C#
const string markedSource = """
using System;
using System.Collections.Generic;

namespace Billing;

public sealed class Invoice
{
    public decimal Total(IReadOnlyList<decimal> lines)
    {
        var subtotal = 0m;
        foreach (var line in lines)
        {
            subtotal += line;
        }

        var total = subtotal * 1.2m;
        return /*caret*/total;
    }
}
""";

const string marker = "/*caret*/";
var position = markedSource.IndexOf(marker, StringComparison.Ordinal);
var source = markedSource.Remove(position, marker.Length);
var tree = CompilationFactory.Parse(source);
var root = tree.GetRoot();
var token = root.FindToken(position);

LessonConsole.Section("The token at the caret");
LessonConsole.Result("caret offset", position);
LessonConsole.Result("token", token.Kind());
LessonConsole.Result("text", token.Text);
LessonConsole.Result("span", $"{token.Span.Start}:{token.Span.Length}");
LessonConsole.Result("parent", token.Parent?.Kind().ToString() ?? "none");

LessonConsole.Section("The chain upward");
foreach (var ancestor in token.Parent!.AncestorsAndSelf())
{
    LessonConsole.Bullet($"{ancestor.Kind()} @ {Display.Location(ancestor.GetLocation())}");
}

LessonConsole.Section("The token just before the caret");
var before = root.FindToken(position - 1);
LessonConsole.Result("token", before.Kind());
LessonConsole.Result("text", before.Text);
LessonConsole.Result("parent", before.Parent?.Kind().ToString() ?? "none");
LessonConsole.Note("The space before the caret belongs to the previous token's trailing trivia, so FindToken reports that token.");

LessonConsole.Section("FindNode by span");
var node = root.FindNode(token.Span);
LessonConsole.Result("node kind", node.Kind());
LessonConsole.Result("node span", $"{node.Span.Start}:{node.Span.Length}");
