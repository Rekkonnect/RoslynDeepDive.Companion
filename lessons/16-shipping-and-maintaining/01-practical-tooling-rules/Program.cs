using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Practical tooling rules: four checks before shipping");

//lang=C#
var querySource = """
using System;
using System.Collections.Generic;

public class Animal
{
    public string Name { get; set; } = "";
}

public sealed class Dog : Animal
{
    public int BarkVolume { get; set; }
}

public static class QueryExtensions
{
    public static IEnumerable<Dog> Where(this IEnumerable<Animal> source, Func<Animal, bool> predicate)
    {
        foreach (var item in source)
        {
            if (predicate(item) && item is Dog dog)
            {
                yield return dog;
            }
        }
    }

    public static IEnumerable<Dog> OrderBy(this IEnumerable<Dog> source, Func<Dog, int> key)
    {
        var list = new List<Dog>(source);
        list.Sort((left, right) => key(left).CompareTo(key(right)));
        return list;
    }
}

public static class Query
{
    public static IEnumerable<Dog> Run(IEnumerable<Animal> animals) =>
        from animal in animals
        where animal.Name.Length > 2
        orderby animal.BarkVolume
        select animal;
}
""";

var (queryCompilation, queryTree) = CompilationFactory.CreateWithTree(querySource, "RangeQueryDemo");
var queryModel = queryCompilation.GetSemanticModel(queryTree);
var queryRoot = queryTree.GetRoot();
var whereClause = queryRoot.DescendantNodes().OfType<WhereClauseSyntax>().Single();
var orderByClause = queryRoot.DescendantNodes().OfType<OrderByClauseSyntax>().Single();
var whereUse = whereClause.DescendantNodes().OfType<IdentifierNameSyntax>()
    .First(name => name.Identifier.Text == "animal");
var orderUse = orderByClause.DescendantNodes().OfType<IdentifierNameSyntax>()
    .First(name => name.Identifier.Text == "animal");
var whereSymbol = queryModel.GetSymbolInfo(whereUse).Symbol;
var orderSymbol = queryModel.GetSymbolInfo(orderUse).Symbol;

LessonConsole.Section("Range variables bind at the use site");
LessonConsole.Result("where use", Display.Symbol(queryModel.GetTypeInfo(whereUse).Type!));
LessonConsole.Result("orderby use", Display.Symbol(queryModel.GetTypeInfo(orderUse).Type!));
LessonConsole.Result("symbol kind", whereSymbol?.Kind);
LessonConsole.Result("same range variable", SymbolEqualityComparer.Default.Equals(whereSymbol, orderSymbol));
LessonConsole.Note("The symbol has no single Type; ask the model at the node where it is used.");

//lang=C#
var expressionSource = """
public static class Numbers
{
    public static int[] All() => [1, 2, 3];
}
""";

var oldTree = CompilationFactory.Parse(
    expressionSource,
    CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp11));
var oldCompilation = CompilationFactory.Create([oldTree], "OldLanguageDemo");
var oldErrors = oldCompilation.GetDiagnostics()
    .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
    .ToList();
var newTree = CompilationFactory.Parse(expressionSource);
var newCompilation = CompilationFactory.Create([newTree], "NewLanguageDemo");
var newErrors = newCompilation.GetDiagnostics()
    .Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

LessonConsole.Section("The target language version is part of the input");
LessonConsole.Result("C# 11 errors", oldErrors.Count);
if (oldErrors.Count > 0)
{
    LessonConsole.Bullet(Display.Diagnostic(oldErrors[0]));
}

LessonConsole.Result("C# 15 errors", newErrors);
LessonConsole.Note("A rewrite must fit the target project's LangVersion, not the compiler's latest.");

var checks = new (string Rule, bool Passes)[]
{
    ("compiler-loaded code targets netstandard2.0", true),
    ("shared helpers ship as a versioned library", true),
    ("generated text chooses \\n explicitly", true),
    ("generator reports its own input-contract failures", true),
    ("analyzer owns configurable policy and fixes", true),
    ("new generator work uses an incremental pipeline", true),
};

LessonConsole.Section("Policy checklist");
foreach (var (Rule, Passes) in checks)
{
    LessonConsole.Result(Passes ? "pass" : "fail", Rule);
}

LessonConsole.Note("These are architectural choices; the lab records them, it does not prove them.");
