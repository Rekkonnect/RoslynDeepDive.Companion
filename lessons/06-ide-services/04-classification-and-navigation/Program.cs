using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Classification;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.Text;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("Classification and navigation: one caret, several services");

//lang=C#
var source = """
using System;

namespace Routing;

public partial class RouteTable
{
    public void Add(string route) => _routes.Add(route);
}

public partial class RouteTable
{
    private readonly System.Collections.Generic.List<string> _routes = new();
}

public static class Router
{
    public static void Register()
    {
        var table = new RouteTable();
        table.Add("/health");
        Console.WriteLine(table);
    }
}
""";

using var session = WorkspaceFactory.Create(source, "Routing", "Routes.cs");
var document = session.Document;
var root = (await document.GetSyntaxRootAsync())!;
var spans = await Classifier.GetClassifiedSpansAsync(
    document,
    new TextSpan(0, source.Length),
    CancellationToken.None);

var classPosition = source.IndexOf("class RouteTable", StringComparison.Ordinal) + "class ".Length;
var addPosition = source.IndexOf("table.Add", StringComparison.Ordinal) + "table.".Length;
var consolePosition = source.IndexOf("Console.WriteLine", StringComparison.Ordinal);

await DescribeAsync("RouteTable", classPosition);
await DescribeAsync("Add", addPosition);
await DescribeAsync("Console", consolePosition);

LessonConsole.Note("A symbol with no source declaration reports metadata for every definition.");

async Task DescribeAsync(string label, int position)
{
    var token = root.FindToken(position);
    var classification = spans
        .Where(span => span.TextSpan.Contains(token.SpanStart))
        .Select(span => span.ClassificationType)
        .FirstOrDefault() ?? "none";

    var symbol = await SymbolFinder.FindSymbolAtPositionAsync(document, position, CancellationToken.None);
    if (symbol is null)
    {
        LessonConsole.Result(label, $"{classification}|unresolved");
        return;
    }

    var definitions = symbol.DeclaringSyntaxReferences
        .Select(reference => reference.GetSyntax().GetLocation())
        .OrderBy(location => location.SourceSpan.Start)
        .Select(FormatPosition)
        .ToArray();

    var references = await SymbolFinder.FindReferencesAsync(symbol, document.Project.Solution, CancellationToken.None);
    var referencePositions = references
        .SelectMany(group => group.Locations)
        .Select(location => location.Location)
        .OrderBy(location => location.SourceSpan.Start)
        .Select(FormatPosition)
        .ToArray();

    var definitionText = definitions.Length == 0 ? "metadata" : string.Join(";", definitions);
    var referenceText = referencePositions.Length == 0 ? "none" : string.Join(";", referencePositions);
    LessonConsole.Result(label, $"{classification}|defs={definitionText}|refs={referenceText}");
}

static string FormatPosition(Location location)
{
    var start = location.GetLineSpan().StartLinePosition;
    return $"{start.Line + 1}:{start.Character + 1}";
}
