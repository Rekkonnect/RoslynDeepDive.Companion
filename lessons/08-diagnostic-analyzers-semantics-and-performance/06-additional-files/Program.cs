using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Additional files as configuration: read once, report on the code");

var configuration = """
# Public API names reserved by the platform team
Manager

Util
Util
""";

//lang=C#
var source = """
namespace Inventory;

public sealed class Manager
{
}

internal sealed class Util
{
}

public sealed class ReportBuilder
{
    public void Util()
    {
    }

    public void Build()
    {
    }
}

public sealed class Warehouse
{
    public string Manager { get; set; } = "";
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "AdditionalFiles");
var options = new AnalyzerOptions([new InMemoryAdditionalText("config/forbidden-api.txt", configuration)]);
var diagnostics = await compilation
    .WithAnalyzers([new ReservedNameAnalyzer()], options)
    .GetAnalyzerDiagnosticsAsync();

LessonConsole.Section("Diagnostics in source order");
foreach (var diagnostic in diagnostics.OrderBy(item => item.Location.SourceSpan.Start))
{
    LessonConsole.Bullet(Display.Diagnostic(diagnostic));
}

var entries = configuration
    .Replace("\r\n", "\n", StringComparison.Ordinal)
    .Split('\n')
    .Select(line => line.Trim())
    .Where(line => line.Length != 0 && !line.StartsWith('#'))
    .Distinct(StringComparer.Ordinal)
    .OrderBy(value => value, StringComparer.Ordinal)
    .ToArray();

LessonConsole.Result("configuration file", "config/forbidden-api.txt");
LessonConsole.Result("entries", string.Join(", ", entries));
LessonConsole.Result("diagnostics", diagnostics.Length);
LessonConsole.Note("The internal Util type and the Manager property are outside the rule.");
LessonConsole.Note("The config is read once in a compilation-start action and never touched from a callback.");

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ReservedNameAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor Rule = new(
        id: "RDD1201",
        title: "Public API uses a reserved name",
        messageFormat: "'{0}' is reserved by forbidden-api.txt",
        category: "Naming",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var reserved = ReadReservedNames(start.Options, start.CancellationToken);
            if (reserved.Count == 0)
            {
                return;
            }

            start.RegisterSymbolAction(
                symbolContext => AnalyzeSymbol(symbolContext, reserved),
                SymbolKind.NamedType,
                SymbolKind.Method);
        });
    }

    private static HashSet<string> ReadReservedNames(AnalyzerOptions options, CancellationToken cancellationToken)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in options.AdditionalFiles)
        {
            if (!file.Path.EndsWith("forbidden-api.txt", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var text = file.GetText(cancellationToken);
            if (text is null)
            {
                continue;
            }

            foreach (var line in text.Lines)
            {
                var value = line.ToString().Trim();
                if (value.Length == 0 || value.StartsWith('#'))
                {
                    continue;
                }

                names.Add(value);
            }
        }

        return names;
    }

    private static void AnalyzeSymbol(SymbolAnalysisContext context, HashSet<string> reserved)
    {
        var symbol = context.Symbol;
        if (symbol.DeclaredAccessibility != Accessibility.Public)
        {
            return;
        }

        if (symbol is IMethodSymbol method && method.MethodKind != MethodKind.Ordinary)
        {
            return;
        }

        if (symbol is not IMethodSymbol && symbol is not INamedTypeSymbol)
        {
            return;
        }

        if (!reserved.Contains(symbol.Name))
        {
            return;
        }

        var location = symbol.Locations.FirstOrDefault(candidate => candidate.IsInSource);
        if (location is null)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, location, symbol.Name));
    }
}

public sealed class InMemoryAdditionalText(string path, string text) : AdditionalText
{
    private readonly SourceText _text = SourceText.From(text);

    public override string Path { get; } = path;

    public override SourceText GetText(CancellationToken cancellationToken = default) => _text;
}
