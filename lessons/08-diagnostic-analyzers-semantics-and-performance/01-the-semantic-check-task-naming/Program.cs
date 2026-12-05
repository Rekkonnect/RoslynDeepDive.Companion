using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Awaitable naming: ask the pattern, not the type name");

//lang=C#
var source = """
using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace Jobs
{
    public sealed class RetryTicket
    {
        public RetryAwaiter GetAwaiter() => new();
    }

    public readonly struct RetryAwaiter : INotifyCompletion
    {
        public bool IsCompleted => true;
        public int GetResult() => 1;
        public void OnCompleted(Action continuation) { }
    }

    public sealed class VendorTask
    {
    }

    public readonly struct VendorAwaiter : INotifyCompletion
    {
        public bool IsCompleted => true;
        public string GetResult() => "done";
        public void OnCompleted(Action continuation) { }
    }

    public static class VendorExtensions
    {
        public static VendorAwaiter GetAwaiter(this VendorTask task) => new();
    }

    public static class JobRunner
    {
        public static Task Run() => Task.CompletedTask;
        public static ValueTask<int> Count() => new(1);
        public static Task<int> FetchAsync() => Task.FromResult(1);
        public static RetryTicket Retry() => new();
        public static VendorTask Wait() => new();
        public static Vendor.Task Poll() => new();
        public static int Total() => 0;
    }
}

namespace Vendor
{
    public sealed class Task
    {
    }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "AwaitableNaming");
var model = compilation.GetSemanticModel(tree);
var root = tree.GetRoot();
var misnamed = new List<string>();

LessonConsole.Section("Method-by-method awaitability");
foreach (var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
{
    if (method.FirstAncestorOrSelf<ClassDeclarationSyntax>()?.Identifier.Text != "JobRunner")
    {
        continue;
    }

    if (model.GetDeclaredSymbol(method) is not IMethodSymbol symbol)
    {
        continue;
    }

    var awaitable = IsAwaitable(symbol.ReturnType, compilation);
    var hasSuffix = symbol.Name.EndsWith("Async", StringComparison.Ordinal);
    var verdict = awaitable && !hasSuffix ? "flag" : "clean";
    var note = symbol.Name == "Poll" ? " (a name check would misclassify this)" : string.Empty;
    LessonConsole.Result(
        symbol.Name,
        $"{Display.Symbol(symbol.ReturnType)} | awaitable={awaitable} | Async={hasSuffix} | {verdict}{note}");

    if (awaitable && !hasSuffix)
    {
        misnamed.Add(symbol.Name);
    }
}

LessonConsole.Section("Misnamed awaitable methods");
LessonConsole.Result("names", misnamed.Count == 0 ? "none" : string.Join(", ", misnamed));
LessonConsole.Note("Task, ValueTask, a custom instance GetAwaiter and an extension GetAwaiter all count.");
LessonConsole.Note("Vendor.Task is not awaitable, so its name alone is not evidence.");

static bool IsAwaitable(ITypeSymbol type, Compilation compilation)
{
    var getAwaiter = FindGetAwaiter(type, compilation);
    if (getAwaiter is null)
    {
        return false;
    }

    var awaiter = getAwaiter.ReturnType;
    var hasIsCompleted = awaiter.GetMembers("IsCompleted").OfType<IPropertySymbol>()
        .Any(property => !property.IsStatic &&
            property.Type.SpecialType == SpecialType.System_Boolean &&
            property.GetMethod is not null);
    var hasGetResult = awaiter.GetMembers("GetResult").OfType<IMethodSymbol>()
        .Any(method => !method.IsStatic &&
            method.Parameters.Length == 0 &&
            method.TypeParameters.Length == 0);
    var implementsNotify = awaiter.AllInterfaces
        .Any(@interface => @interface.ToDisplayString() == "System.Runtime.CompilerServices.INotifyCompletion");

    return hasIsCompleted && hasGetResult && implementsNotify;
}

static IMethodSymbol? FindGetAwaiter(ITypeSymbol type, Compilation compilation)
{
    if (type is INamedTypeSymbol named)
    {
        for (var current = named; current is not null; current = current.BaseType)
        {
            var instance = current.GetMembers("GetAwaiter").OfType<IMethodSymbol>()
                .FirstOrDefault(method => !method.IsStatic &&
                    method.Parameters.Length == 0 &&
                    method.TypeParameters.Length == 0);
            if (instance is not null)
            {
                return instance;
            }
        }
    }

    return compilation.GetSymbolsWithName("GetAwaiter", SymbolFilter.Member)
        .OfType<IMethodSymbol>()
        .FirstOrDefault(method => method.IsExtensionMethod &&
            method.Parameters.Length == 1 &&
            method.TypeParameters.Length == 0 &&
            compilation.ClassifyCommonConversion(type, method.Parameters[0].Type).IsImplicit);
}
