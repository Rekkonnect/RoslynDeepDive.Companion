using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Symbol visitors: dispatching over a public surface");

//lang=C#
var source = """
namespace Settings;

public abstract class SettingsBase
{
    public string Source { get; } = "default";
}

public sealed class NetworkSettings : SettingsBase
{
    public int Port { get; init; } = 443;
    public string Host { get; init; } = "localhost";
    public event System.EventHandler? Changed;
    public void Validate() { }

    public sealed class Tls
    {
        public bool Enabled { get; init; }
    }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "SymbolVisitorDemo");
var settings = compilation.GetTypeByMetadataName("Settings.NetworkSettings");
if (settings is null)
{
    LessonConsole.Result("type", "none");
    return;
}

var visitor = new PublicSurfaceVisitor();
foreach (var type in new[] { settings, settings.BaseType })
{
    if (type is null)
    {
        continue;
    }

    foreach (var member in type.GetMembers())
    {
        if (!member.IsImplicitlyDeclared && member.DeclaredAccessibility == Accessibility.Public)
        {
            member.Accept(visitor);
        }
    }
}

LessonConsole.Section("Public members of NetworkSettings and its base");
foreach (var line in visitor.Lines.OrderBy(text => text, StringComparer.Ordinal))
{
    LessonConsole.Bullet(line);
}

LessonConsole.Result("members", visitor.Lines.Count);
LessonConsole.Note("The visitor dispatches on kind; the caller decides to walk GetMembers and one base type.");

internal sealed class PublicSurfaceVisitor : SymbolVisitor
{
    public List<string> Lines { get; } = [];

    public override void VisitMethod(IMethodSymbol symbol)
    {
        if (symbol.MethodKind is MethodKind.PropertyGet or MethodKind.PropertySet
            or MethodKind.EventAdd or MethodKind.EventRemove)
        {
            return;
        }

        Add(symbol, "method");
    }

    public override void VisitField(IFieldSymbol symbol) => Add(symbol, "field");

    public override void VisitProperty(IPropertySymbol symbol) => Add(symbol, "property");

    public override void VisitEvent(IEventSymbol symbol) => Add(symbol, "event");

    public override void VisitNamedType(INamedTypeSymbol symbol) => Add(symbol, "type");

    private void Add(ISymbol symbol, string kind) =>
        Lines.Add($"{symbol.ContainingType?.Name ?? "?"}.{symbol.Name} [{kind}]");
}
