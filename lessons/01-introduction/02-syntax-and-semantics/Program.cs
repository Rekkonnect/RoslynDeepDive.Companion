using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Syntax and semantics: two spellings of the same program");

//lang=C#
var inferred = """
class Temperature
{
    public int Celsius { get; } = 21;

    public string Describe()
    {
        var value = Celsius;
        return value.ToString();
    }
}
""";

//lang=C#
var explicitType = """
class Temperature
{
    public int Celsius { get; } = 21;

    public string Describe()
    {
        int value = Celsius;
        return value.ToString();
    }
}
""";

var inferredTree = CompilationFactory.Parse(inferred);
var explicitTree = CompilationFactory.Parse(explicitType);
var inferredRoot = inferredTree.GetRoot();
var explicitRoot = explicitTree.GetRoot();

LessonConsole.Section("The syntax difference");
LessonConsole.Result("trees equivalent", inferredRoot.IsEquivalentTo(explicitRoot));
var inferredType = inferredRoot.DescendantNodes().OfType<VariableDeclarationSyntax>().First().Type;
var explicitTypeNode = explicitRoot.DescendantNodes().OfType<VariableDeclarationSyntax>().First().Type;
LessonConsole.Result("first declaration", inferredType.Kind());
LessonConsole.Result("second declaration", explicitTypeNode.Kind());
LessonConsole.Note("`var` and `int` are different syntax, so the trees are not equivalent.");

LessonConsole.Section("The semantic result");
var (inferredCompilation, inferredCompilationTree) =
    CompilationFactory.CreateWithTree(inferred, "InferredDemo");
var (explicitCompilation, explicitCompilationTree) =
    CompilationFactory.CreateWithTree(explicitType, "ExplicitDemo");
var inferredModel = inferredCompilation.GetSemanticModel(inferredCompilationTree);
var explicitModel = explicitCompilation.GetSemanticModel(explicitCompilationTree);
var inferredReference = inferredCompilationTree.GetRoot().DescendantNodes().OfType<IdentifierNameSyntax>()
    .Last(node => node.Identifier.Text == "value");
var explicitReference = explicitCompilationTree.GetRoot().DescendantNodes().OfType<IdentifierNameSyntax>()
    .Last(node => node.Identifier.Text == "value");
var inferredSymbol = inferredModel.GetTypeInfo(inferredReference).Type;
var explicitSymbol = explicitModel.GetTypeInfo(explicitReference).Type;

LessonConsole.Result("inferred type", inferredSymbol is null ? "none" : Display.Symbol(inferredSymbol));
LessonConsole.Result("explicit type", explicitSymbol is null ? "none" : Display.Symbol(explicitSymbol));
LessonConsole.Note("The spellings differ, but both names bind to the same type.");
