using Microsoft.CodeAnalysis;

namespace RoslynDeepDive.Companion.Roslyn;

/// <summary>
/// Stable, readable formatting for symbols, locations and diagnostics. The labs
/// print these strings instead of relying on default object output.
/// </summary>
public static class Display
{
    public static string Symbol(ISymbol symbol)
    {
        return symbol.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);
    }

    public static string Location(Location? location)
    {
        if (location is null || location.Kind == LocationKind.None)
        {
            return "none";
        }

        var span = location.GetLineSpan();
        var start = span.StartLinePosition;
        var end = span.EndLinePosition;
        return $"({start.Line + 1},{start.Character + 1})-({end.Line + 1},{end.Character + 1})";
    }

    public static string Diagnostic(Diagnostic diagnostic)
    {
        return $"{diagnostic.Id}: {diagnostic.GetMessage()} @ {Location(diagnostic.Location)}";
    }
}
