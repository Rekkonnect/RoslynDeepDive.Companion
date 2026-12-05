using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Introduction to Roslyn: one file, three views");

//lang=C#
var source = """
using System;

public sealed class GreetingService
{
    public string Greet(string name) => $"Hello, {name}";
}
""";

var tree = CompilationFactory.Parse(source);
var root = tree.GetRoot();

LessonConsole.Section("The syntax view");
LessonConsole.Result("root", root.Kind());
LessonConsole.Result("nodes", root.DescendantNodes().Count());
LessonConsole.Result("tokens", root.DescendantTokens().Count());
LessonConsole.Result("Roslyn assembly", typeof(CSharpSyntaxTree).Assembly.GetName().Version);
LessonConsole.Note("The syntax tree is the shape of the text. It does not yet know what the names mean.");

var (compilation, compilationTree) = CompilationFactory.CreateWithTree(source, "IntroductionDemo");
var model = compilation.GetSemanticModel(compilationTree);
var compilationRoot = compilationTree.GetRoot();
var classDeclaration = compilationRoot.DescendantNodes().OfType<ClassDeclarationSyntax>().Single();
var methodDeclaration = classDeclaration.Members.OfType<MethodDeclarationSyntax>().Single();

LessonConsole.Section("The semantic view");
var classSymbol = model.GetDeclaredSymbol(classDeclaration);
var methodSymbol = model.GetDeclaredSymbol(methodDeclaration);
LessonConsole.Result("class symbol", classSymbol is null ? "none" : Display.Symbol(classSymbol));
LessonConsole.Result("method symbol", methodSymbol is null ? "none" : Display.Symbol(methodSymbol));
LessonConsole.Result(
    "semantic errors",
    compilation.GetDiagnostics().Count(d => d.Severity == DiagnosticSeverity.Error));

LessonConsole.Section("Why both views matter");
LessonConsole.Bullet("A tool that only needs the shape can stop at the syntax tree.");
LessonConsole.Bullet("A tool that needs to know what a name refers to asks the semantic model.");
LessonConsole.Bullet("The rest of this companion repo runs those tools against small, real scenarios.");
