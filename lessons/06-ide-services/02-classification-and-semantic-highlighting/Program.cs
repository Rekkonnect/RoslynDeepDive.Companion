using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Classification;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("Classification: token kind is not the same as color category");

//lang=C#
var source = """
using System;

namespace Billing;

public sealed class InvoiceFormatter
{
    public string Format(decimal amount)
    {
        var label = "invoice";
        int copies = 3;
        return $"{label}: {amount:C} x {copies}";
    }
}
""";

using var session = WorkspaceFactory.Create(source, "Billing", "Invoice.cs");
var document = session.Document;
var root = (await document.GetSyntaxRootAsync())!;
var spans = (await Classifier.GetClassifiedSpansAsync(
    document,
    new TextSpan(0, source.Length),
    CancellationToken.None)).ToList();

LessonConsole.Section("Token kind vs classification");

Describe("var label", "var");
Describe("InvoiceFormatter", "InvoiceFormatter");
Describe("Format(", "Format");
Describe("decimal amount", "amount", "decimal ".Length);
Describe("var label", "label", "var ".Length);
Describe("\"invoice\"", "string literal");
Describe("= 3;", "3", "= ".Length);

void Describe(string needle, string label, int offset = 0)
{
    var position = source.IndexOf(needle, StringComparison.Ordinal) + offset;
    var token = root.FindToken(position);
    var classification = spans
        .Where(span => span.TextSpan.Contains(token.SpanStart))
        .Select(span => span.ClassificationType)
        .FirstOrDefault() ?? "none";
    LessonConsole.Result(label, $"{token.Kind()} / {classification}");
}

LessonConsole.Section("Why a token-kind table is not enough");
LessonConsole.Bullet("var, InvoiceFormatter and Format are all IdentifierToken.");
LessonConsole.Bullet("The classifier still returns keyword, class name and method name.");
LessonConsole.Bullet("The editor maps the category name to a color; Roslyn never picks the color.");

LessonConsole.Result("classified spans", spans.Count);
LessonConsole.Result("tokens in the tree", root.DescendantTokens().Count());
LessonConsole.Note("Semantic classification uses the bound symbol; a metadata-only name is classified the same way.");
