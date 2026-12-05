using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Binding: which Describe overload did this call choose?");

//lang=C#
var source = """
namespace Shipping;

public sealed class RateCard
{
    public string Describe(int zone) => $"zone {zone}";
    public string Describe(double weight) => $"weight {weight}";
    public string Describe(string code) => $"code {code}";

    public void Audit()
    {
        Describe(3);
        Describe(3.5);
        Describe("3");
        Describe(3L);
        Describe(true);
    }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "OverloadDemo");
var model = compilation.GetSemanticModel(tree);
var root = tree.GetRoot();

LessonConsole.Section("Calls in source order");
var calls = root.DescendantNodes().OfType<InvocationExpressionSyntax>()
    .Where(invocation => invocation.Expression.ToString() == "Describe")
    .ToList();

foreach (var call in calls)
{
    var argument = call.ArgumentList.Arguments.Single().Expression;
    var argumentType = model.GetTypeInfo(argument).Type;
    var info = model.GetSymbolInfo(call);

    var outcome = info.Symbol is IMethodSymbol method
        ? Display.Symbol(method)
        : $"unresolved|{info.CandidateReason} ({info.CandidateSymbols.Length} candidates)";

    LessonConsole.Result(
        $"{call} [{argumentType?.ToDisplayString() ?? "none"}]",
        outcome);
}

LessonConsole.Section("Why the long call chose double");
var longCall = calls.Single(call => call.ArgumentList.Arguments.Single().Expression.ToString() == "3L");
var longConversion = model.GetConversion(longCall.ArgumentList.Arguments.Single().Expression);
LessonConsole.Result("long -> double", longConversion);

var failed = calls.Single(call => call.ArgumentList.Arguments.Single().Expression.ToString() == "true");
var failedInfo = model.GetSymbolInfo(failed);
LessonConsole.Result("failed call candidates", string.Join(", ", failedInfo.CandidateSymbols.Select(Display.Symbol)));
LessonConsole.Note("A call that does not bind still has syntax and candidate symbols; only the winning symbol is absent.");
