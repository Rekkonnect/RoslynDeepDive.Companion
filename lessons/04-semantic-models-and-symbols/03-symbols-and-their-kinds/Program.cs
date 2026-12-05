using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Symbols and their kinds: an index of what a file declares");

//lang=C#
var source = """
namespace Billing;

public sealed class Invoice
{
    public const string Currency = "EUR";
    public required string Number { get; init; }
    public decimal Amount { get; private set; }

    public Invoice(string number, decimal amount)
    {
        Number = number;
        Amount = amount;
    }

    public decimal WithTax(decimal rate)
    {
        var tax = Amount * rate;
        return Amount + tax;
    }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "SymbolKindsDemo");
var model = compilation.GetSemanticModel(tree);
var root = tree.GetRoot();

ISymbol? Declared(SyntaxNode node) => node switch
{
    TypeDeclarationSyntax => model.GetDeclaredSymbol(node),
    BaseMethodDeclarationSyntax => model.GetDeclaredSymbol(node),
    PropertyDeclarationSyntax => model.GetDeclaredSymbol(node),
    ParameterSyntax => model.GetDeclaredSymbol(node),
    VariableDeclaratorSyntax => model.GetDeclaredSymbol(node),
    _ => null,
};

var symbols = root.DescendantNodes()
    .Select(Declared)
    .OfType<ISymbol>()
    .Where(symbol => !symbol.IsImplicitlyDeclared)
    .ToList();

LessonConsole.Section("Declarations in source order");
foreach (var symbol in symbols)
{
    LessonConsole.Bullet($"{symbol.Kind}: {Display.Symbol(symbol)}");
}

LessonConsole.Section("Count by kind");
foreach (var group in symbols.GroupBy(symbol => symbol.Kind).OrderBy(group => group.Key.ToString(), StringComparer.Ordinal))
{
    LessonConsole.Result(group.Key.ToString(), group.Count());
}

LessonConsole.Note("The same API, GetDeclaredSymbol, answers for types, methods, properties, parameters and locals.");
