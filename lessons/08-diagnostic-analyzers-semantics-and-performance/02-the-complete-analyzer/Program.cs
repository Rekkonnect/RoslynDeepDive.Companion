using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("The complete analyzer: two rules, one method callback");

//lang=C#
var source = """
using System.Threading.Tasks;

namespace Ingestion;

public sealed class FeedPump
{
    public async void Start()
    {
        await Task.Delay(1);
    }

    public Task Warm() => Task.CompletedTask;

    public Task<int> DrainAsync() => Task.FromResult(0);

    public void Stop()
    {
    }

    public async Task FlushAsync()
    {
        await Task.Delay(1);
    }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "CompleteAnalyzer");
var diagnostics = await compilation
    .WithAnalyzers([new AsyncContractAnalyzer()])
    .GetAnalyzerDiagnosticsAsync();

LessonConsole.Section("Diagnostics in source order");
foreach (var diagnostic in diagnostics.OrderBy(item => item.Location.SourceSpan.Start))
{
    LessonConsole.Bullet(Display.Diagnostic(diagnostic));
}

LessonConsole.Result("total", diagnostics.Length);
LessonConsole.Result("async void", diagnostics.Count(item => item.Id == AsyncContractAnalyzer.AsyncVoidRule.Id));
LessonConsole.Result("awaitable naming", diagnostics.Count(item => item.Id == AsyncContractAnalyzer.AwaitableNamingRule.Id));
LessonConsole.Note("Start reports the async void rule; Warm reports the naming rule even though it is not async.");
LessonConsole.Note("DrainAsync and FlushAsync already have the suffix; Stop is plain void.");

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AsyncContractAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor AsyncVoidRule = new(
        id: "RDD0801",
        title: "Avoid async void methods",
        messageFormat: "Method '{0}' should not be async void",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor AwaitableNamingRule = new(
        id: "RDD0802",
        title: "Awaitable-returning methods should end with Async",
        messageFormat: "Awaitable-returning method '{0}' should end with Async",
        category: "Naming",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [AsyncVoidRule, AwaitableNamingRule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
    }

    private static void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is not MethodDeclarationSyntax method ||
            context.SemanticModel.GetDeclaredSymbol(method) is not IMethodSymbol symbol)
        {
            return;
        }

        AnalyzeAsyncVoid(context, method, symbol);
        AnalyzeAwaitableNaming(context, method, symbol);
    }

    private static void AnalyzeAsyncVoid(
        SyntaxNodeAnalysisContext context,
        MethodDeclarationSyntax method,
        IMethodSymbol symbol)
    {
        if (!symbol.IsAsync || !symbol.ReturnsVoid)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            AsyncVoidRule,
            method.Identifier.GetLocation(),
            symbol.Name));
    }

    private static void AnalyzeAwaitableNaming(
        SyntaxNodeAnalysisContext context,
        MethodDeclarationSyntax method,
        IMethodSymbol symbol)
    {
        if (!IsAwaitable(symbol.ReturnType, context.SemanticModel.Compilation) ||
            symbol.Name.EndsWith("Async", StringComparison.Ordinal))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            AwaitableNamingRule,
            method.Identifier.GetLocation(),
            symbol.Name));
    }

    private static bool IsAwaitable(ITypeSymbol type, Compilation compilation)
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

    private static IMethodSymbol? FindGetAwaiter(ITypeSymbol type, Compilation compilation)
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
}
