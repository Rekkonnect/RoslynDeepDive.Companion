using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("C# 15 through Roslyn: one source, two language versions");

//lang=C#
var source = """
using System;
using System.Collections.Generic;

public sealed record Circle(double Radius);
public sealed record Square(double Side);

public union Shape(Circle, Square);

public closed class Payment { }
public sealed class CardPayment : Payment { }
public sealed class CashPayment : Payment { }

public static class Catalog
{
    public static Shape Unit() => new Circle(1.0);

    public static HashSet<string> Tags() =>
        [with(StringComparer.OrdinalIgnoreCase), "Priority", "priority"];
}
""";

var csharp14 = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp14);
var csharp15 = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp15);

LessonConsole.Section("The version gate");
LessonConsole.Result("C# 14 parse errors", CountParseErrors(source, csharp14));
LessonConsole.Result("C# 15 parse errors", CountParseErrors(source, csharp15));

var tree = CompilationFactory.Parse(source, csharp15);
var compilation = CompilationFactory.Create([tree], "CSharp15GateDemo");
var model = compilation.GetSemanticModel(tree);
var root = tree.GetRoot();

LessonConsole.Section("The bound C# 15 constructs");
var union = root.DescendantNodes().OfType<UnionDeclarationSyntax>().Single();
var unionType = model.GetDeclaredSymbol(union);
LessonConsole.Result(
    "union",
    unionType is null
        ? "none"
        : unionType.Name + " -> " + string.Join(", ", unionType.UnionCaseTypes.Select(type => type.Name)));
LessonConsole.Result(
    "union shape",
    unionType is null
        ? "none"
        : "TypeKind=" + unionType.TypeKind + ", IsUnion=" + unionType.IsUnion);

var creation = root.DescendantNodes().OfType<ObjectCreationExpressionSyntax>().Single();
LessonConsole.Result("case conversion", model.GetConversion(creation).IsUnion);

var closedDeclaration = root.DescendantNodes()
    .OfType<ClassDeclarationSyntax>()
    .Single(declaration => declaration.Modifiers.Any(SyntaxKind.ClosedKeyword));
var closedType = model.GetDeclaredSymbol(closedDeclaration);
var descendants = compilation.GetSymbolsWithName(_ => true, SymbolFilter.Type)
    .OfType<INamedTypeSymbol>()
    .Where(type => SymbolEqualityComparer.Default.Equals(type.BaseType, closedType))
    .Select(type => type.Name)
    .OrderBy(name => name, StringComparer.Ordinal)
    .ToArray();
LessonConsole.Result(
    "closed type",
    closedType is null
        ? "none"
        : closedType.Name + " -> IsClosed=" + closedType.IsClosed +
          ", descendants=" + string.Join(",", descendants));

var collection = root.DescendantNodes().OfType<CollectionExpressionSyntax>().Single();
var operation = model.GetOperation(collection) as ICollectionExpressionOperation;
var convertedType = model.GetTypeInfo(collection).ConvertedType;
var construct = operation?.ConstructMethod;
LessonConsole.Result(
    "collection target",
    convertedType?.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat) ?? "none");
LessonConsole.Result("with element", collection.Elements.FirstOrDefault() is WithElementSyntax);
LessonConsole.Result("construct method", construct?.ContainingType.Name ?? "none");
LessonConsole.Result("construct arguments", operation?.ConstructArguments.Length ?? 0);
LessonConsole.Result("elements", operation?.Elements.Length ?? 0);
LessonConsole.Note("The token spelling did not change between versions; the parser and the symbol decide what it means.");
LessonConsole.Note("A union needs the .NET 11 runtime types, so the compilation uses the Net110 reference set.");

static int CountParseErrors(string source, CSharpParseOptions options)
{
    return CSharpSyntaxTree.ParseText(source, options)
        .GetDiagnostics()
        .Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
}
