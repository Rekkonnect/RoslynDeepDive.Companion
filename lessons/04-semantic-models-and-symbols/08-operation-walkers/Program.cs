using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Operation walkers: auditing a pricing body's calls and allocations");

//lang=C#
var source = """
using System;

namespace Billing;

public sealed record Discount(decimal Amount);

public sealed class DiscountPipeline
{
    public decimal Apply(decimal subtotal, decimal rate)
    {
        decimal Clamp(decimal value) => Math.Max(0m, value);
        Func<decimal, decimal> scale = amount => amount * rate;
        var discount = new Discount(scale(subtotal));
        Action audit = () => Console.WriteLine("discount applied");
        audit();
        return Clamp(subtotal - discount.Amount);
    }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "OperationWalkerDemo");
var model = compilation.GetSemanticModel(tree);
var root = tree.GetRoot();
var method = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
    .Single(declaration => declaration.Identifier.Text == "Apply");

var body = model.GetOperation(method.Body!);
if (body is null)
{
    LessonConsole.Result("body operation", "none");
    return;
}

var walker = new CallAuditWalker();
walker.Visit(body);

LessonConsole.Section("Calls and allocations inside Apply");
foreach (var (Line, Column, Text) in walker.Entries
    .OrderBy(entry => entry.Line)
    .ThenBy(entry => entry.Column)
    .ThenBy(entry => entry.Text, StringComparer.Ordinal))
{
    LessonConsole.Bullet($"{Line}:{Column} {Text}");
}

LessonConsole.Result("entries", walker.Entries.Count);
LessonConsole.Note("The base calls carry the walk into the local function, the lambda and their arguments.");

internal sealed class CallAuditWalker : OperationWalker
{
    public List<(int Line, int Column, string Text)> Entries { get; } = [];

    public override void VisitInvocation(IInvocationOperation operation)
    {
        Record(operation, $"call {Describe(operation.TargetMethod)}");
        base.VisitInvocation(operation);
    }

    public override void VisitObjectCreation(IObjectCreationOperation operation)
    {
        Record(operation, $"new {operation.Type?.ToDisplayString() ?? "?"}");
        base.VisitObjectCreation(operation);
    }

    private void Record(IOperation operation, string text)
    {
        if (operation.Syntax is null)
        {
            return;
        }

        var start = operation.Syntax.GetLocation().GetLineSpan().StartLinePosition;
        Entries.Add((start.Line + 1, start.Character + 1, text));
    }

    private static string Describe(IMethodSymbol method) =>
        $"{method.ContainingType?.ToDisplayString() ?? "?"}.{method.Name}";
}
