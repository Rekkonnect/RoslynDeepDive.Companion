using System;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Testing.Model;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("The test fixture APIs: running an analyzer in memory");

//lang=C#
var source = """
using System;

public sealed class ImportJob
{
    public void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception)
        {
        }
    }
}
""";

var test = new BroadCatchTest
{
    TestCode = source,
};

test.ExpectedDiagnostics.Add(
    new DiagnosticResult(BroadCatchAnalyzer.Rule)
        .WithSpan(11, 16, 11, 25)
        .WithMessage("Catch a specific exception type instead of Exception"));

await test.RunAsync();

LessonConsole.Section("Fixture result");
LessonConsole.Result("status", "passed");
LessonConsole.Result("sources", test.TestState.Sources.Count);
LessonConsole.Result("expected diagnostics", test.ExpectedDiagnostics.Count);
LessonConsole.Result("analyzer", nameof(BroadCatchAnalyzer));
LessonConsole.Note("The fixture built an in-memory solution and compared ID, severity, span and message.");
LessonConsole.Note("CreateSolutionAsync was overridden to use the repo's Net110 reference set.");

try
{
    new DefaultVerifier().Equal(2, 3, "intentional verifier failure");
}
catch (InvalidOperationException exception)
{
    LessonConsole.Result("verifier failure", exception.Message);
}

LessonConsole.Note("DefaultVerifier throws on a failed assertion; it does not choose what to compare.");
LessonConsole.Note("The fixture owns the comparison; the verifier only reports each primitive result.");

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BroadCatchAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor Rule = new(
        "LAB3001",
        "Catch a specific exception",
        "Catch a specific exception type instead of Exception",
        "Reliability",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.CatchClause);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var catchClause = (CatchClauseSyntax)context.Node;
        if (catchClause.Declaration?.Type is not IdentifierNameSyntax type ||
            type.Identifier.Text != "Exception")
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, type.GetLocation()));
    }
}

file sealed class BroadCatchTest : Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerTest<BroadCatchAnalyzer, DefaultVerifier>
{
    protected override async Task<Solution> CreateSolutionAsync(
        ProjectId projectId,
        EvaluatedProjectState projectState,
        CancellationToken cancellationToken)
    {
        var compilationOptions = CreateCompilationOptions()
            .WithOutputKind(projectState.OutputKind)
            .WithAssemblyIdentityComparer(ReferenceAssemblies.Default.AssemblyIdentityComparer);
        var parseOptions = CreateParseOptions()
            .WithDocumentationMode(projectState.DocumentationMode);
        var workspace = await CreateWorkspaceAsync();

        return workspace.CurrentSolution
            .AddProject(projectId, projectState.Name, projectState.Name, projectState.Language)
            .WithProjectCompilationOptions(projectId, compilationOptions)
            .WithProjectParseOptions(projectId, parseOptions)
            .AddMetadataReferences(projectId, Basic.Reference.Assemblies.Net110.References.All);
    }
}
