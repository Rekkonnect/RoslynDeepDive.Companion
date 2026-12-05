using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Lowering: what the compiler leaves behind");

//lang=C#
const string source = """
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Telemetry;

public sealed class Probe
{
    public async Task<int> ReadAsync()
    {
        await Task.Delay(1);
        return 42;
    }

    public IEnumerable<int> Steps()
    {
        yield return 1;
        yield return 2;
    }

    public Func<int> Counter()
    {
        var next = 0;
        return () => ++next;
    }

    public int Double(int value) => value * 2;
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "LoweringDemo");
using var stream = new MemoryStream();
var result = compilation.Emit(stream);
LessonConsole.Result("emit succeeded", result.Success);
if (!result.Success)
{
    foreach (var diagnostic in result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error))
    {
        LessonConsole.Bullet(Display.Diagnostic(diagnostic));
    }
}

stream.Position = 0;
var assembly = Assembly.Load(stream.ToArray());
var root = tree.GetRoot();

LessonConsole.Section("Source declarations");
LessonConsole.Result("types written by hand", root.DescendantNodes().OfType<ClassDeclarationSyntax>().Count());
LessonConsole.Result("methods written by hand", root.DescendantNodes().OfType<MethodDeclarationSyntax>().Count());

LessonConsole.Section("Types in the emitted assembly");
var types = assembly.GetTypes().OrderBy(type => type.Name, StringComparer.Ordinal).ToArray();
foreach (var type in types)
{
    var generated = type.IsDefined(typeof(CompilerGeneratedAttribute), false);
    LessonConsole.Bullet($"{type.Name} | compiler-generated={generated} | nested={type.IsNested}");
}

LessonConsole.Result("emitted types", types.Length);
LessonConsole.Note("The state machines and the closure are lowering's work; their names and shapes are not a public contract.");

LessonConsole.Section("The plain method");
var doubleMethod = assembly.GetType("Telemetry.Probe")!.GetMethod("Double")!;
var body = doubleMethod.GetMethodBody()!;
LessonConsole.Result("IL bytes", body.GetILAsByteArray()!.Length);
LessonConsole.Result("locals", body.LocalVariables.Count);
LessonConsole.Result("max stack", body.MaxStackSize);
