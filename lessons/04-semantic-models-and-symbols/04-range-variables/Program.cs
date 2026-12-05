using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Range variables: names whose type lives at the use site");

//lang=C#
var source = """
using System.Linq;

public sealed class StockItem
{
    public string Name { get; init; } = "";
    public int Quantity { get; init; }
}

public static class StockReport
{
    public static string Build(StockItem[] inventory)
    {
        var report = from item in inventory
                     let inStock = item.Quantity > 0
                     where inStock
                     orderby item.Name
                     select item.Name;

        return string.Join(", ", report);
    }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "RangeVariableDemo");
var model = compilation.GetSemanticModel(tree);
var root = tree.GetRoot();
var query = root.DescendantNodes().OfType<QueryExpressionSyntax>().Single();

LessonConsole.Section("Variables declared by the query");
var declared = query.DescendantNodes().OfType<QueryClauseSyntax>()
    .Select(clause => (Clause: clause, Symbol: model.GetDeclaredSymbol(clause)))
    .Where(pair => pair.Symbol is not null)
    .ToList();

foreach (var (clause, symbol) in declared)
{
    LessonConsole.Result(
        $"{symbol!.Name} ({clause.Kind()})",
        $"{symbol.Kind} | {(symbol.Kind == SymbolKind.RangeVariable ? "IRangeVariableSymbol" : symbol.GetType().Name)}");

    var uses = query.DescendantNodes().OfType<IdentifierNameSyntax>()
        .Where(identifier => identifier.Identifier.ValueText == symbol.Name);

    foreach (var use in uses)
    {
        var useType = model.GetTypeInfo(use).Type;
        LessonConsole.Bullet(
            $"{Display.Location(use.GetLocation())} {use} : {useType?.ToDisplayString() ?? "none"}");
    }
}

LessonConsole.Section("A local for contrast");
var local = root.DescendantNodes().OfType<VariableDeclaratorSyntax>()
    .Select(declarator => model.GetDeclaredSymbol(declarator))
    .OfType<ILocalSymbol>()
    .Single(symbol => symbol.Name == "report");
LessonConsole.Result(local.Name, $"{local.Kind} | {local.Type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString()}");

LessonConsole.Note("The range variable symbol carries a name and a kind, but no Type property. Ask GetTypeInfo where it is used.");
