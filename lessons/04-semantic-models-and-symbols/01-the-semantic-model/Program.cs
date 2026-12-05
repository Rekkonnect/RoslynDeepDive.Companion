using System;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("The semantic model: what the compiler knows about a basket");

//lang=C#
var source = """
namespace Checkout;

public sealed class Basket
{
    private const decimal TaxRate = 0.2m;
    public decimal Subtotal { get; } = 84.50m;

    public decimal Total()
    {
        var tax = Subtotal * TaxRate;
        var total = Subtotal + tax;
        return total;
    }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "SemanticModelDemo");
var model = compilation.GetSemanticModel(tree);
var root = tree.GetRoot();

LessonConsole.Section("What `var` became");
var locals = root.DescendantNodes().OfType<VariableDeclaratorSyntax>()
    .Select(declarator => model.GetDeclaredSymbol(declarator))
    .OfType<ILocalSymbol>()
    .ToList();

foreach (var local in locals)
{
    LessonConsole.Result(
        local.Name,
        $"{local.Type.ToDisplayString()} | declared by {local.DeclaringSyntaxReferences.Length} syntax node(s)");
}

LessonConsole.Section("What the names refer to");
var property = root.DescendantNodes().OfType<PropertyDeclarationSyntax>()
    .Single(declaration => declaration.Identifier.Text == "Subtotal");
var propertySymbol = model.GetDeclaredSymbol(property);
LessonConsole.Result("Subtotal symbol", propertySymbol is null ? "none" : Display.Symbol(propertySymbol));

var taxReference = root.DescendantNodes().OfType<IdentifierNameSyntax>()
    .First(identifier => identifier.Identifier.Text == "TaxRate");
var constant = model.GetConstantValue(taxReference);
LessonConsole.Result(
    "TaxRate constant",
    constant.HasValue
        ? Convert.ToString(constant.Value, CultureInfo.InvariantCulture) ?? "none"
        : "not a constant");

var firstProduct = root.DescendantNodes().OfType<BinaryExpressionSyntax>()
    .First(expression => expression.Left.ToString() == "Subtotal");
LessonConsole.Result(
    "type of `Subtotal * TaxRate`",
    model.GetTypeInfo(firstProduct).Type?.ToDisplayString() ?? "none");

LessonConsole.Note("The text says `var`; the semantic model says decimal. Only the model was asked.");
