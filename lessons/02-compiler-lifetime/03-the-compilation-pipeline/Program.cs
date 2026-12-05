using System;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("The compilation pipeline: parse, declare, bind, generate, lower, emit");

//lang=C#
const string source = """
namespace Pricing;

public static partial class PriceCalculator
{
    public const decimal TaxRate = 0.2m;

    public static decimal WithoutTax(decimal gross) => gross / (1m + TaxRate);
}
""";

//lang=C#
const string generatedSource = """
using System.Threading.Tasks;

namespace Pricing;

public static partial class PriceCalculator
{
    public static decimal WithTax(decimal net) => net * (1m + TaxRate);

    public static async Task<decimal> WithTaxAsync(decimal net)
    {
        await Task.Yield();
        return net * (1m + TaxRate);
    }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "PipelineDemo");
var root = tree.GetRoot();

LessonConsole.Section("1. Parse");
LessonConsole.Result("root", root.Kind());
LessonConsole.Result("tokens", root.DescendantTokens().Count());

var model = compilation.GetSemanticModel(tree);
var classDeclaration = root.DescendantNodes().OfType<ClassDeclarationSyntax>().Single();
var classSymbol = model.GetDeclaredSymbol(classDeclaration);

LessonConsole.Section("2. Declare");
LessonConsole.Result("declared type", classSymbol is null ? "none" : Display.Symbol(classSymbol));
LessonConsole.Result("declared members", classSymbol is null ? 0 : classSymbol.GetMembers().Length);

LessonConsole.Section("3. Bind");
var taxReference = root.DescendantNodes().OfType<IdentifierNameSyntax>()
    .First(n => n.Identifier.Text == "TaxRate");
var taxSymbol = model.GetSymbolInfo(taxReference).Symbol;
LessonConsole.Result("TaxRate binds to", taxSymbol is null ? "unresolved" : $"{taxSymbol.Kind} {taxSymbol.Name}");
LessonConsole.Result("errors", compilation.GetDiagnostics().Count(d => d.Severity == DiagnosticSeverity.Error));

LessonConsole.Section("4. Generate");
var generatedTree = CompilationFactory.Parse(generatedSource);
var withGenerated = compilation.AddSyntaxTrees(generatedTree);
#pragma warning disable CA1829 // SyntaxTrees is IEnumerable in this API.
LessonConsole.Result("trees before", compilation.SyntaxTrees.Count());
LessonConsole.Result("trees after", withGenerated.SyntaxTrees.Count());
#pragma warning restore CA1829
var generatedClass = generatedTree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>().Single();
var generatedModel = withGenerated.GetSemanticModel(generatedTree);
var generatedSymbol = generatedModel.GetDeclaredSymbol(generatedClass);
var generatedMethods = generatedSymbol is null
    ? 0
    : generatedSymbol.GetMembers().OfType<IMethodSymbol>().Count(m => m.MethodKind == MethodKind.Ordinary);
LessonConsole.Result("ordinary methods after generation", generatedMethods);
LessonConsole.Note("A source generator adds trees the same way; binding runs again over the larger compilation.");

LessonConsole.Section("5. Lower and emit");
using var peStream = new MemoryStream();
var emitResult = withGenerated.Emit(peStream);
LessonConsole.Result("emit succeeded", emitResult.Success);
LessonConsole.Result("assembly bytes", peStream.Length);
if (!emitResult.Success)
{
    foreach (var diagnostic in emitResult.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error))
    {
        LessonConsole.Bullet(Display.Diagnostic(diagnostic));
    }
}

peStream.Position = 0;
using var peReader = new PEReader(peStream);
var metadata = peReader.GetMetadataReader();
var compilerGenerated = metadata.TypeDefinitions
    .Select(handle => metadata.GetTypeDefinition(handle))
    .Select(type => metadata.GetString(type.Name))
    .Where(name => name.Contains('<') && name != "<Module>")
    .OrderBy(name => name, StringComparer.Ordinal)
    .ToArray();
LessonConsole.Result("compiler-generated types", compilerGenerated.Length);
foreach (var name in compilerGenerated)
{
    LessonConsole.Bullet(name);
}

LessonConsole.Note("Lowering is internal; the async state machine in metadata is where its work becomes visible.");
