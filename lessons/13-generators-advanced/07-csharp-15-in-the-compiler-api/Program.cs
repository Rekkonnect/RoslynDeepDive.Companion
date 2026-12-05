using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("C# 15 in the compiler API: payment settlement");

//lang=C#
var source = """
using System.Collections.Generic;

public sealed record Approved(string Reference);
public sealed record Declined(string Reason);

public union PaymentResult(Approved, Declined);

public closed class LedgerEntry { }
public sealed class DebitEntry : LedgerEntry { }
public sealed class CreditEntry : LedgerEntry { }

public static class Settlement
{
    public static PaymentResult Approve() => new Approved("A-1");

    public static List<string> Build(string id) =>
        [with(capacity: 2), id, "posted"];
}
""";

var tree = CompilationFactory.Parse(source);
var compilation = CompilationFactory.Create([tree], "CSharp15ApiDemo");
var model = compilation.GetSemanticModel(tree);
var root = tree.GetRoot();

LessonConsole.Section("Union: syntax and symbol");
var union = root.DescendantNodes().OfType<UnionDeclarationSyntax>().Single();
var syntaxCases = union.ParameterList?.Parameters
    .Select(parameter => parameter.Type?.ToString() ?? "?")
    .ToArray() ?? [];
var unionType = model.GetDeclaredSymbol(union);
var symbolCases = unionType?.UnionCaseTypes
    .Select(type => type.Name)
    .OrderBy(name => name, StringComparer.Ordinal)
    .ToArray() ?? [];
LessonConsole.Result("declaration", union.Identifier.Text);
LessonConsole.Result("syntax cases", string.Join(", ", syntaxCases));
LessonConsole.Result("symbol cases", string.Join(", ", symbolCases));
LessonConsole.Result(
    "symbol shape",
    unionType is null ? "none" : unionType.TypeKind + ", IsUnion=" + unionType.IsUnion);

var creation = root.DescendantNodes().OfType<ObjectCreationExpressionSyntax>().Single();
var conversion = model.GetConversion(creation);
LessonConsole.Result(
    "case conversion",
    "IsUnion=" + conversion.IsUnion + " at " + Display.Location(creation.GetLocation()));

LessonConsole.Section("Closed hierarchy");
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
    "modifier",
    closedDeclaration.Modifiers.First(modifier => modifier.IsKind(SyntaxKind.ClosedKeyword)).Text);
LessonConsole.Result(
    "symbol",
    closedType is null
        ? "none"
        : closedType.Name + ", IsClosed=" + closedType.IsClosed + ", IsAbstract=" + closedType.IsAbstract);
LessonConsole.Result("descendants", string.Join(", ", descendants));

LessonConsole.Section("Collection expression arguments");
var collection = root.DescendantNodes().OfType<CollectionExpressionSyntax>().Single();
var collectionOperation = model.GetOperation(collection) as ICollectionExpressionOperation;
var construct = collectionOperation?.ConstructMethod;
LessonConsole.Result(
    "target",
    model.GetTypeInfo(collection).ConvertedType?
        .ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat) ?? "none");
LessonConsole.Result("with element", collection.Elements.FirstOrDefault() is WithElementSyntax);
LessonConsole.Result(
    "construct",
    construct is null
        ? "none"
        : construct.ContainingType.Name +
          "(" + string.Join(
              ", ",
              construct.Parameters.Select(parameter =>
                  parameter.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat))) + ")");
LessonConsole.Result("construct arguments", collectionOperation?.ConstructArguments.Length ?? 0);
LessonConsole.Result("elements", collectionOperation?.Elements.Length ?? 0);
LessonConsole.Note("The union is a struct symbol, not a new TypeKind; IsUnion and UnionCaseTypes carry the distinction.");
LessonConsole.Note("The collection's with(...) arguments reach the operation through ConstructMethod and ConstructArguments.");
LessonConsole.Note("The closed modifier is contextual syntax, and IsClosed is the symbol-level answer.");
