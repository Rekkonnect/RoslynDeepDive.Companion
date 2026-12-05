using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Target typing and syntax sugar: what the context supplies");

//lang=C#
var source = """
using System.Collections.Generic;

record Endpoint(string Host, int Port);

class Settings
{
    void Load()
    {
        Endpoint primary = new("api.example.test", 443);
        List<string> tags = ["edge", "public"];
        Endpoint backup = primary with { Port = 8443 };
        long timeout = 30;
        object payload = 42;
        foreach (var tag in tags) { }
    }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "TargetTypingDemo");
var model = compilation.GetSemanticModel(tree);
var root = tree.GetRoot();

LessonConsole.Section("Expressions that take their type from the context");
Describe(root.DescendantNodes().OfType<ImplicitObjectCreationExpressionSyntax>().Single());
Describe(root.DescendantNodes().OfType<CollectionExpressionSyntax>().Single());
Describe(root.DescendantNodes().OfType<WithExpressionSyntax>().Single());
Describe(Initializer("timeout"));
Describe(Initializer("payload"));

LessonConsole.Section("A statement with no expression type");
var loop = root.DescendantNodes().OfType<ForEachStatementSyntax>().Single();
var loopOperation = model.GetOperation(loop);
LessonConsole.Result(
    loop.Kind().ToString(),
    $"operation={Friendly(loopOperation)} | type=none | converted=none | conversion=none");

ExpressionSyntax Initializer(string name) =>
    root.DescendantNodes().OfType<VariableDeclaratorSyntax>()
        .Single(declarator => declarator.Identifier.Text == name)
        .Initializer!.Value;

void Describe(ExpressionSyntax expression)
{
    var typeInfo = model.GetTypeInfo(expression);
    var conversion = model.GetConversion(expression);
    var operation = model.GetOperation(expression);

    LessonConsole.Result(
        expression.Kind().ToString(),
        $"operation={Friendly(operation)} | type={Name(typeInfo.Type)} | converted={Name(typeInfo.ConvertedType)} | conversion={conversion}");
}

static string Name(ITypeSymbol? type) => type?.ToDisplayString() ?? "none";

static string Friendly(IOperation? operation) => operation switch
{
    null => "none",
    IForEachLoopOperation => "ForEachLoop",
    IUsingOperation => "Using",
    IWithOperation => "With",
    ICollectionExpressionOperation => "CollectionExpression",
    _ => operation.Kind.ToString(),
};

LessonConsole.Note("Syntax names the shape; Type and ConvertedType separate the expression from its target.");
