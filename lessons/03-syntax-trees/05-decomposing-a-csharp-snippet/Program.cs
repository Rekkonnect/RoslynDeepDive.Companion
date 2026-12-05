using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Decomposing a C# snippet: an outline for review");

//lang=C#
const string source = """
using System;
using System.Collections.Generic;

namespace Orders.Api;

public sealed record Order(string Id, decimal Total);

public interface IOrderStore
{
    IReadOnlyList<Order> All();
}

public sealed class OrderReport
{
    private readonly IOrderStore _store;

    public OrderReport(IOrderStore store) => _store = store;

    public decimal Sum()
    {
        var total = 0m;
        foreach (var order in _store.All())
        {
            if (order.Total > 0m)
            {
                total += order.Total;
            }
        }

        return total;
    }
}
""";

var tree = CompilationFactory.Parse(source);
var root = tree.GetRoot();
var nodes = root.DescendantNodes().ToArray();

LessonConsole.Section("Counts");
LessonConsole.Result("usings", nodes.OfType<UsingDirectiveSyntax>().Count());
LessonConsole.Result("namespaces", nodes.OfType<BaseNamespaceDeclarationSyntax>().Count());
LessonConsole.Result("types", nodes.Count(node => node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax));
LessonConsole.Result("methods", nodes.OfType<MethodDeclarationSyntax>().Count());
LessonConsole.Result("tokens", root.DescendantTokens().Count());
LessonConsole.Result("trivia", root.DescendantTrivia(descendIntoTrivia: true).Count());

LessonConsole.Section("Outline");
foreach (var node in root.DescendantNodesAndSelf().Where(IsOutlineNode))
{
    var depth = node.Ancestors().Count();
    var line = node.GetLocation().GetLineSpan().StartLinePosition;
    LessonConsole.Line($"{new string(' ', depth * 2)}+-- {node.Kind()} @{line.Line + 1}:{line.Character + 1}");
}

static bool IsOutlineNode(SyntaxNode node) =>
    node is CompilationUnitSyntax
        or BaseNamespaceDeclarationSyntax
        or BaseTypeDeclarationSyntax
        or DelegateDeclarationSyntax
        or MethodDeclarationSyntax
        or ConstructorDeclarationSyntax
        or PropertyDeclarationSyntax
        or IfStatementSyntax
        or ForEachStatementSyntax
        or ReturnStatementSyntax;
