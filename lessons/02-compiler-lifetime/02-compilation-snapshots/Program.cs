using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Compilation snapshots: two projects, one frozen reference");

//lang=C#
const string contractsV1 = """
namespace Contracts;

public sealed record Shipment(string Id, double WeightKg);
""";

//lang=C#
const string contractsV2 = """
namespace Contracts;

public sealed record Shipment(string Id, double MassKg);
""";

//lang=C#
const string reportV1 = """
using Contracts;

namespace Reporting;

public static class Label
{
    public static string Describe(Shipment shipment)
        => $"{shipment.Id}: {shipment.WeightKg:0.0} kg";
}
""";

var reportV2 = reportV1.Replace("WeightKg", "MassKg", StringComparison.Ordinal);

var contracts1Tree = CompilationFactory.Parse(contractsV1);
var contracts1 = CompilationFactory.Create([contracts1Tree], "Contracts");
var reference1 = contracts1.ToMetadataReference();

var report1Tree = CompilationFactory.Parse(reportV1);
var report1 = CompilationFactory.Create([report1Tree], "Reporting", [reference1]);

LessonConsole.Section("A project reference held in memory");
LessonConsole.Result("reference kind", reference1.GetType().Name);
var report1Model = report1.GetSemanticModel(report1Tree);
var weightAccess = report1Tree.GetRoot().DescendantNodes().OfType<MemberAccessExpressionSyntax>()
    .Single(m => m.Name.Identifier.Text == "WeightKg");
var weightSymbol = report1Model.GetSymbolInfo(weightAccess).Symbol;
LessonConsole.Result("bound member", weightSymbol is null ? "unresolved" : Display.Symbol(weightSymbol));
LessonConsole.Result("declaring assembly", weightSymbol?.ContainingAssembly?.Name ?? "none");

LessonConsole.Section("A new contracts snapshot");
var contracts2Tree = CompilationFactory.Parse(contractsV2);
var contracts2 = CompilationFactory.Create([contracts2Tree], "Contracts");
var reference2 = contracts2.ToMetadataReference();
var report2Tree = CompilationFactory.Parse(reportV1);
var report2 = CompilationFactory.Create([report2Tree], "Reporting", [reference2]);
var report2Errors = report2.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
LessonConsole.Result("old Reporting errors", report1.GetDiagnostics().Count(d => d.Severity == DiagnosticSeverity.Error));
LessonConsole.Result("new Reporting errors", report2Errors.Length);
LessonConsole.Result("first new error", report2Errors.Length == 0 ? "none" : report2Errors[0].Id);

LessonConsole.Section("The consumer catches up");
var report3Tree = CompilationFactory.Parse(reportV2);
var report3 = CompilationFactory.Create([report3Tree], "Reporting", [reference2]);
var report3Model = report3.GetSemanticModel(report3Tree);
var massAccess = report3Tree.GetRoot().DescendantNodes().OfType<MemberAccessExpressionSyntax>()
    .Single(m => m.Name.Identifier.Text == "MassKg");
var massSymbol = report3Model.GetSymbolInfo(massAccess).Symbol;
LessonConsole.Result("new errors", report3.GetDiagnostics().Count(d => d.Severity == DiagnosticSeverity.Error));
LessonConsole.Result("bound member", massSymbol is null ? "unresolved" : Display.Symbol(massSymbol));
LessonConsole.Result("declaring assembly", massSymbol?.ContainingAssembly?.Name ?? "none");
LessonConsole.Note("The old Reporting snapshot still binds WeightKg because its Contracts reference is frozen too.");
