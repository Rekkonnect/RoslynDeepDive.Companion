using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Locations and analyzer actions: choose the span you want to squiggle");

//lang=C#
var source = """
using System;
using System.Net.Http;

namespace Payments;

public sealed class PaymentClient
{
    public void Send(HttpClient client)
    {
        try
        {
            _ = client.PostAsync("/pay", null);
        }
        catch (HttpRequestException ex)
        {
            throw ex;
        }
    }

    public void SendSafe(HttpClient client)
    {
        try
        {
            _ = client.PostAsync("/pay", null);
        }
        catch (HttpRequestException)
        {
            throw;
        }
    }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "Locations");
var diagnostics = await compilation
    .WithAnalyzers([new RethrowAnalyzer()])
    .GetAnalyzerDiagnosticsAsync();

LessonConsole.Section("Diagnostics in source order");
foreach (var diagnostic in diagnostics.OrderBy(item => item.Location.SourceSpan.Start))
{
    LessonConsole.Bullet(Display.Diagnostic(diagnostic));
}
LessonConsole.Result("count", diagnostics.Length);

var rethrow = tree.GetRoot()
    .DescendantNodes()
    .OfType<ThrowStatementSyntax>()
    .Single(statement => statement.Expression is IdentifierNameSyntax);

LessonConsole.Section("The same mistake, three possible spans");
LessonConsole.Result("throw keyword", Display.Location(rethrow.ThrowKeyword.GetLocation()));
LessonConsole.Result("thrown expression", Display.Location(rethrow.Expression!.GetLocation()));
LessonConsole.Result("whole statement", Display.Location(rethrow.GetLocation()));
LessonConsole.Note("The analyzer reports the throw keyword: one token, exactly where the stack trace is reset.");

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RethrowAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor Rule = new(
        id: "RDD0401",
        title: "Do not rethrow the caught exception object",
        messageFormat: "Rethrowing '{0}' resets the stack trace; use 'throw;'",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeThrow, SyntaxKind.ThrowStatement);
    }

    private static void AnalyzeThrow(SyntaxNodeAnalysisContext context)
    {
        var statement = (ThrowStatementSyntax)context.Node;
        if (statement.Expression is not IdentifierNameSyntax identifier)
        {
            return;
        }

        var catchClause = statement.FirstAncestorOrSelf<CatchClauseSyntax>();
        if (catchClause?.Declaration is null)
        {
            return;
        }

        var caught = context.SemanticModel.GetDeclaredSymbol(catchClause.Declaration);
        var thrown = context.SemanticModel.GetSymbolInfo(identifier).Symbol;
        if (caught is null || !SymbolEqualityComparer.Default.Equals(caught, thrown))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            Rule,
            statement.ThrowKeyword.GetLocation(),
            identifier.Identifier.Text));
    }
}
