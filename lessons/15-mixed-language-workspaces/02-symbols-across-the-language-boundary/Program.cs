using System;
using System.IO;
using Microsoft.CodeAnalysis;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("Symbols across a boundary: a key that survives two compilations");

//lang=C#
var librarySource = """
namespace Pricing.Contracts
{
    public sealed class Order
    {
        public decimal Total { get; set; }
    }

    public sealed class OrderLine
    {
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
    }
}
""";

//lang=C#
var consumerSource = """
using Pricing.Contracts;

namespace Storefront
{
    public sealed class Order
    {
        public decimal Total { get; set; }
    }

    public static class Cart
    {
        public static decimal Sum(OrderLine line) => line.UnitPrice * line.Quantity;
    }
}
""";

var libraryCompilation = CompilationFactory.Create(librarySource, "Pricing.Contracts");
using var image = new MemoryStream();
var emitResult = libraryCompilation.Emit(image);
if (!emitResult.Success)
{
    throw new InvalidOperationException("The library did not compile.");
}

var libraryReference = MetadataReference.CreateFromImage(image.ToArray());
using var session = WorkspaceFactory.Create(consumerSource, "Storefront", "Storefront.cs");
var consumerProject = session.Project.AddMetadataReference(libraryReference);
if (!session.Workspace.TryApplyChanges(consumerProject.Solution))
{
    throw new InvalidOperationException("The workspace rejected the metadata reference.");
}

var appliedProject = session.Workspace.CurrentSolution.GetProject(session.Project.Id)
    ?? throw new InvalidOperationException("The consumer project disappeared.");
var consumerCompilation = await appliedProject.GetCompilationAsync()
    ?? throw new InvalidOperationException("The consumer project did not compile.");

var libraryType = libraryCompilation.GetTypeByMetadataName("Pricing.Contracts.Order")
    ?? throw new InvalidOperationException("The library type was not found.");
var consumerType = consumerCompilation.GetTypeByMetadataName("Pricing.Contracts.Order")
    ?? throw new InvalidOperationException("The referenced type was not found.");
var localType = consumerCompilation.GetTypeByMetadataName("Storefront.Order")
    ?? throw new InvalidOperationException("The local type was not found.");

LessonConsole.Section("Two views of Pricing.Contracts.Order");
LessonConsole.Result("library view", TypeKey(libraryType));
LessonConsole.Result("consumer view", TypeKey(consumerType));
LessonConsole.Result("same key", TypeKey(libraryType) == TypeKey(consumerType));
LessonConsole.Result(
    "reference equal",
    SymbolEqualityComparer.Default.Equals(libraryType, consumerType));
LessonConsole.Result("display name", Display.Symbol(consumerType));

LessonConsole.Section("A local type with the same short name");
LessonConsole.Result("local view", TypeKey(localType));
LessonConsole.Result("same key as the library", TypeKey(localType) == TypeKey(libraryType));
LessonConsole.Note("Each compilation builds its own symbols, even from identical metadata.");
LessonConsole.Note("The assembly name and the fully qualified type name make a stable key.");
LessonConsole.Note("The local Storefront.Order is a different type with a different key.");

static string TypeKey(INamedTypeSymbol type) =>
    $"{type.ContainingAssembly.Identity.Name}|{type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}";
