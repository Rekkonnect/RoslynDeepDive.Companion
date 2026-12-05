using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Classification;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.Text;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("LSP and IDE services: protocol on top, workspace below");

//lang=C#
var source = """
using System;

namespace Fleet;

public interface IVehicle
{
    string Id { get; }
    int Wheels { get; }
}

public sealed class Bicycle : IVehicle
{
    public string Id => "B-01";
    public int Wheels => 2;
}

public sealed class Bus : IVehicle
{
    public string Id => "BUS-7";
    public int Wheels => 6;
}

public static class FleetReport
{
    public static string Describe(IVehicle vehicle) => $"{vehicle.Id}: {vehicle.Wheels} wheels";
}
""";

using var session = WorkspaceFactory.Create(source, "Fleet", "Fleet.cs");
var document = session.Document;
var text = (await document.GetTextAsync()).ToString();
var root = (await document.GetSyntaxRootAsync())!;

LessonConsole.Section("Capabilities the server can advertise");
foreach (var capability in new[]
{
    "textDocument/definition",
    "textDocument/references",
    "textDocument/implementation",
    "textDocument/hover",
    "textDocument/semanticTokens",
})
{
    LessonConsole.Bullet(capability);
}

LessonConsole.Note("LSP carries these requests as JSON-RPC; this lab answers them in process.");

var bicyclePosition = source.IndexOf("class Bicycle", StringComparison.Ordinal) + "class ".Length;
var wheelsPosition = source.IndexOf("int Wheels", StringComparison.Ordinal) + "int ".Length;
var vehiclePosition = source.IndexOf("IVehicle vehicle", StringComparison.Ordinal) + "IVehicle ".Length;
var idPosition = source.IndexOf("vehicle.Id", StringComparison.Ordinal) + "vehicle.".Length;
var stringPosition = source.IndexOf("string Id", StringComparison.Ordinal);

var bicycle = await SymbolFinder.FindSymbolAtPositionAsync(document, bicyclePosition, CancellationToken.None);
var wheels = await SymbolFinder.FindSymbolAtPositionAsync(document, wheelsPosition, CancellationToken.None);
var vehicle = await SymbolFinder.FindSymbolAtPositionAsync(document, vehiclePosition, CancellationToken.None);
var id = await SymbolFinder.FindSymbolAtPositionAsync(document, idPosition, CancellationToken.None);
var stringType = await SymbolFinder.FindSymbolAtPositionAsync(document, stringPosition, CancellationToken.None);

LessonConsole.Section("Answers from the IDE services");

var definition = bicycle?.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax().GetLocation();
LessonConsole.Result("definition of Bicycle", Display.Location(definition));
var stringDefinition = stringType?.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax().GetLocation();
LessonConsole.Result("definition of string", stringDefinition is null ? "metadata" : Display.Location(stringDefinition));

var references = await SymbolFinder.FindReferencesAsync(id!, document.Project.Solution, CancellationToken.None);
var referenceLocations = references
    .SelectMany(group => group.Locations)
    .Select(location => Display.Location(location.Location))
    .OrderBy(value => value, StringComparer.Ordinal)
    .ToArray();
LessonConsole.Result("references to Id", referenceLocations.Length == 0 ? "none" : string.Join(", ", referenceLocations));

var implementations = await SymbolFinder.FindImplementationsAsync(
    wheels!,
    document.Project.Solution,
    projects: null,
    CancellationToken.None);
var implementationNames = implementations
    .Select(symbol => Display.Symbol(symbol))
    .OrderBy(value => value, StringComparer.Ordinal)
    .ToArray();
LessonConsole.Result("implementations of Wheels", implementationNames.Length == 0 ? "none" : string.Join(", ", implementationNames));

LessonConsole.Result("hover on vehicle", vehicle is null ? "none" : $"{vehicle.Kind}: {Display.Symbol(vehicle)}");

var classified = await Classifier.GetClassifiedSpansAsync(document, new TextSpan(0, text.Length), CancellationToken.None);
var bicycleToken = root.FindToken(bicyclePosition);
var classification = classified
    .Where(span => span.TextSpan.Contains(bicycleToken.SpanStart))
    .Select(span => span.ClassificationType)
    .FirstOrDefault() ?? "none";
LessonConsole.Result("semantic token for Bicycle", $"{bicycleToken.Kind()} / {classification}");

LessonConsole.Note("The workspace supplies the project; the services calculate the answers; LSP only transports them.");
