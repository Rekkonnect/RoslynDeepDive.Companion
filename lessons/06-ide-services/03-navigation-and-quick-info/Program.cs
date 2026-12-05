using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FindSymbols;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("Navigation and quick info: bind one symbol, ask several questions");

//lang=C#
var source = """
using System;

namespace Monitoring;

public interface IProbe
{
    string Read();
}

public sealed class CpuProbe : IProbe
{
    public string Read() => "cpu";
}

public sealed class DiskProbe : IProbe
{
    public string Read() => "disk";
}

public static class ProbeRunner
{
    public static void Run(IProbe probe)
    {
        Console.WriteLine(probe.Read());
    }
}
""";

using var session = WorkspaceFactory.Create(source, "Monitoring", "Probes.cs");
var document = session.Document;

var probePosition = source.IndexOf("interface IProbe", StringComparison.Ordinal) + "interface ".Length;
var readPosition = source.IndexOf("probe.Read", StringComparison.Ordinal) + "probe.".Length;
var consolePosition = source.IndexOf("Console.WriteLine", StringComparison.Ordinal);

await NavigateAsync("IProbe declaration", probePosition);
await NavigateAsync("Read call", readPosition);
await NavigateAsync("Console type", consolePosition);

LessonConsole.Note("Quick info is the display string plus documentation; this table shows the display string.");

async Task NavigateAsync(string label, int position)
{
    var symbol = await SymbolFinder.FindSymbolAtPositionAsync(document, position, CancellationToken.None);
    LessonConsole.Section(label);
    if (symbol is null)
    {
        LessonConsole.Result("symbol", "none");
        return;
    }

    var definition = symbol.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax().GetLocation();
    var references = await SymbolFinder.FindReferencesAsync(symbol, document.Project.Solution, CancellationToken.None);
    var implementations = await SymbolFinder.FindImplementationsAsync(
        symbol,
        document.Project.Solution,
        projects: null,
        CancellationToken.None);

    var referenceLocations = references
        .SelectMany(group => group.Locations)
        .Select(location => Display.Location(location.Location))
        .OrderBy(value => value, StringComparer.Ordinal)
        .ToArray();
    var implementationNames = implementations
        .Select(item => Display.Symbol(item))
        .OrderBy(value => value, StringComparer.Ordinal)
        .ToArray();

    LessonConsole.Result("symbol", $"{symbol.Kind} {Display.Symbol(symbol)}");
    LessonConsole.Result("definition", definition is null ? "metadata" : Display.Location(definition));
    LessonConsole.Result("references", referenceLocations.Length == 0 ? "none" : string.Join(", ", referenceLocations));
    LessonConsole.Result("implementations", implementationNames.Length == 0 ? "none" : string.Join(", ", implementationNames));
}
