using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Method-like symbols: every callable is not an ordinary method");

//lang=C#
var source = """
namespace Geometry;

public readonly struct Meters
{
    public double Value { get; }

    public Meters(double value) => Value = value;

    public static Meters operator +(Meters left, Meters right) =>
        new(left.Value + right.Value);

    public static implicit operator double(Meters meters) => meters.Value;

    public double Rounded()
    {
        double Round(double value) => System.Math.Round(value, 2);
        return Round(Value);
    }

    public double RoundedWithExtra() => this.Add(1).Value;
}

public static class MeterExtensions
{
    public static Meters Add(this Meters meters, double extra) =>
        new(meters.Value + extra);
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "MethodKindsDemo");
var model = compilation.GetSemanticModel(tree);
var root = tree.GetRoot();

static void Report(string label, ISymbol? symbol)
{
    if (symbol is not IMethodSymbol method)
    {
        LessonConsole.Result(label, "none");
        return;
    }

    var reducedFrom = method.ReducedFrom is null
        ? "none"
        : Display.Symbol(method.ReducedFrom);
    LessonConsole.Result(
        label,
        $"{method.MethodKind} | {method.MetadataName} | extension={method.IsExtensionMethod} | reducedFrom={reducedFrom}");
}

LessonConsole.Section("Declarations");
Report("constructor", model.GetDeclaredSymbol(
    root.DescendantNodes().OfType<ConstructorDeclarationSyntax>().Single()));
Report("property getter", model.GetDeclaredSymbol(
    root.DescendantNodes().OfType<AccessorDeclarationSyntax>()
        .Single(accessor => accessor.IsKind(SyntaxKind.GetAccessorDeclaration))));
Report("operator +", model.GetDeclaredSymbol(
    root.DescendantNodes().OfType<OperatorDeclarationSyntax>().Single()));
Report("implicit conversion", model.GetDeclaredSymbol(
    root.DescendantNodes().OfType<ConversionOperatorDeclarationSyntax>().Single()));
Report("local function", model.GetDeclaredSymbol(
    root.DescendantNodes().OfType<LocalFunctionStatementSyntax>().Single()));
Report("extension declaration", model.GetDeclaredSymbol(
    root.DescendantNodes().OfType<MethodDeclarationSyntax>()
        .Single(method => method.Identifier.Text == "Add")));

LessonConsole.Section("A call site");
var extensionCall = root.DescendantNodes().OfType<InvocationExpressionSyntax>()
    .Single(invocation => invocation.Expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "Add" });
Report($"{extensionCall}", model.GetSymbolInfo(extensionCall).Symbol);

LessonConsole.Note("The declaration `Add` is Ordinary. The reduced call is ReducedExtension with a ReducedFrom link.");
