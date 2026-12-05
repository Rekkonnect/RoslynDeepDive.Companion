using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Async void, a syntax-only rule");

//lang=C#
var source = """
using System.Threading.Tasks;

namespace Media;

public sealed class TranscodeJob
{
    public async void Start()
    {
        await Task.Delay(10);
    }

    public async Task PublishAsync()
    {
        await Task.Delay(10);
    }

    public void Cancel()
    {
    }

    public void Schedule()
    {
        async void Retry()
        {
            await Task.Delay(5);
        }

        Retry();
    }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "AsyncVoidRule");
var root = tree.GetRoot();

LessonConsole.Section("What the syntax pass can see without binding");
LessonConsole.Result("methods scanned", root.DescendantNodes().OfType<MethodDeclarationSyntax>().Count());
LessonConsole.Result("local functions scanned", root.DescendantNodes().OfType<LocalFunctionStatementSyntax>().Count());
LessonConsole.Note("The rule needs the async modifier and a void return type; both are tokens and syntax.");

var diagnostics = await compilation
    .WithAnalyzers([new AsyncVoidAnalyzer()])
    .GetAnalyzerDiagnosticsAsync();

LessonConsole.Section("Diagnostics in source order");
foreach (var diagnostic in diagnostics.OrderBy(item => item.Location.SourceSpan.Start))
{
    LessonConsole.Bullet(Display.Diagnostic(diagnostic));
}

LessonConsole.Result("flagged async void", diagnostics.Length);
LessonConsole.Note("PublishAsync returns Task and Cancel is not async, so neither is flagged.");
LessonConsole.Note("The local function Retry is included because async void is unsafe there too.");

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AsyncVoidAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor Rule = new(
        id: "RDD0201",
        title: "Avoid async void methods and local functions",
        messageFormat: "'{0}' is async void and cannot be awaited",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
        context.RegisterSyntaxNodeAction(AnalyzeLocalFunction, SyntaxKind.LocalFunctionStatement);
    }

    private static void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var method = (MethodDeclarationSyntax)context.Node;
        if (!IsAsyncVoid(method.Modifiers, method.ReturnType))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            Rule,
            method.Identifier.GetLocation(),
            method.Identifier.Text));
    }

    private static void AnalyzeLocalFunction(SyntaxNodeAnalysisContext context)
    {
        var localFunction = (LocalFunctionStatementSyntax)context.Node;
        if (!IsAsyncVoid(localFunction.Modifiers, localFunction.ReturnType))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            Rule,
            localFunction.Identifier.GetLocation(),
            localFunction.Identifier.Text));
    }

    private static bool IsAsyncVoid(SyntaxTokenList modifiers, TypeSyntax returnType)
    {
        return modifiers.Any(SyntaxKind.AsyncKeyword) &&
            returnType is PredefinedTypeSyntax predefined &&
            predefined.Keyword.IsKind(SyntaxKind.VoidKeyword);
    }
}
