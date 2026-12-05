using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Syntax walkers: an audit of return paths");

//lang=C#
const string source = """
using System;
using System.Collections.Generic;

namespace Pricing;

public sealed class QuoteCalculator
{
    public decimal Quote(decimal basePrice, bool discounted)
    {
        if (basePrice < 0m)
        {
            return 0m;
        }

        Func<decimal, decimal> applyDiscount = value =>
        {
            if (value > 100m)
            {
                return value * 0.9m;
            }

            return value;
        };

        decimal Clamp(decimal value)
        {
            if (value < 0m)
            {
                return 0m;
            }

            return value;
        }

        var total = applyDiscount(basePrice);
        if (discounted)
        {
            return Clamp(total) * 0.95m;
        }

        return total;
    }

    public int Count(IReadOnlyList<int> values)
    {
        var count = 0;
        foreach (var value in values)
        {
            if (value > 0)
            {
                count++;
            }
        }

        return count;
    }
}
""";

var tree = CompilationFactory.Parse(source);
var root = tree.GetRoot();
var methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>().ToArray();

LessonConsole.Section("Every return in the subtree, including deferred bodies");
foreach (var method in methods)
{
    var all = method.DescendantNodes().OfType<ReturnStatementSyntax>().Count();
    LessonConsole.Result(method.Identifier.Text, all);
}

LessonConsole.Section("Only the returns that belong to the method");
foreach (var method in methods)
{
    var walker = new OwnReturnWalker();
    walker.Visit(method);
    LessonConsole.Result(
        method.Identifier.Text,
        $"{walker.Returns.Count} at {string.Join(", ", walker.Returns)}; skipped lambdas={walker.SkippedLambdas}, local functions={walker.SkippedLocalFunctions}");
}

LessonConsole.Note("A return inside a lambda or local function returns from that body, not from the method being audited.");

sealed class OwnReturnWalker : CSharpSyntaxWalker
{
    public List<string> Returns { get; } = [];

    public int SkippedLambdas { get; private set; }

    public int SkippedLocalFunctions { get; private set; }

    public override void VisitReturnStatement(ReturnStatementSyntax node)
    {
        var position = node.GetLocation().GetLineSpan().StartLinePosition;
        Returns.Add($"{position.Line + 1}:{position.Character + 1}");
        base.VisitReturnStatement(node);
    }

    public override void VisitSimpleLambdaExpression(SimpleLambdaExpressionSyntax node)
    {
        SkippedLambdas++;
    }

    public override void VisitParenthesizedLambdaExpression(ParenthesizedLambdaExpressionSyntax node)
    {
        SkippedLambdas++;
    }

    public override void VisitLocalFunctionStatement(LocalFunctionStatementSyntax node)
    {
        SkippedLocalFunctions++;
    }
}
