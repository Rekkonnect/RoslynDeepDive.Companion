using System;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Operation visitors: classifying one bound expression at a time");

var expressions = new[]
{
    "42",
    "1 + 2 * 3",
    "(System.IComparable)42",
    "new System.Text.StringBuilder()",
    "System.Math.Max(1, 2)",
    "nameof(System.String)",
    "true",
};

LessonConsole.Section("What each rule expression became");
foreach (var expression in expressions)
{
    var source = $$"""
class Rule
{
    object Evaluate() => {{expression}};
}
""";

    var (compilation, tree) = CompilationFactory.CreateWithTree(source, "OperationVisitorDemo");
    if (compilation.GetDiagnostics().Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error))
    {
        LessonConsole.Result(expression, "invalid");
        continue;
    }

    var model = compilation.GetSemanticModel(tree);
    var returned = tree.GetRoot().DescendantNodes().OfType<ArrowExpressionClauseSyntax>().Single().Expression;
    var operation = model.GetOperation(returned);
    if (operation is null)
    {
        LessonConsole.Result(expression, "no operation");
        continue;
    }

    var describer = new ExpressionDescriber();
    describer.Visit(operation);
    LessonConsole.Result(expression, describer.Text ?? "none");
}

LessonConsole.Note("The visitor classifies only the root operation. Nested literals and conversions are not visited.");

internal sealed class ExpressionDescriber : OperationVisitor
{
    public string? Text { get; private set; }

    public override void VisitLiteral(ILiteralOperation operation) =>
        Text = $"literal:{Name(operation.Type)}:{Format(operation.ConstantValue)}";

    public override void VisitInvocation(IInvocationOperation operation) =>
        Text = $"call:{Name(operation.TargetMethod.ContainingType)}.{operation.TargetMethod.Name}";

    public override void VisitObjectCreation(IObjectCreationOperation operation) =>
        Text = $"new:{Name(operation.Type)}";

    public override void VisitBinaryOperator(IBinaryOperation operation) =>
        Text = $"binary:{operation.OperatorKind}";

    public override void VisitConversion(IConversionOperation operation) =>
        Text = $"conversion:{Name(operation.Type)}";

    public override void DefaultVisit(IOperation operation) =>
        Text = $"other:{operation.Kind}";

    private static string Name(ITypeSymbol? type) => type?.ToDisplayString() ?? "none";

    private static string Format(Optional<object?> value)
    {
        if (!value.HasValue)
        {
            return "none";
        }

        return value.Value switch
        {
            bool flag => flag ? "true" : "false",
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture) ?? "none",
            null => "null",
            var other => other.ToString() ?? "none",
        };
    }
}
