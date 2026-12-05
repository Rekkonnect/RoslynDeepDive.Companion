using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("From IL to the JIT: the compiler stops, the runtime starts");

//lang=C#
const string source = """
namespace Shipping;

public static class Postage
{
    public static int GramsToOunces(int grams)
    {
        var ounces = grams * 100 / 2835;
        return ounces == 0 && grams > 0 ? 1 : ounces;
    }

    public static int TotalGrams(int[] weights)
    {
        var total = 0;
        for (var i = 0; i < weights.Length; i++)
        {
            total += weights[i];
        }

        return total;
    }
}
""";

var (compilation, _) = CompilationFactory.CreateWithTree(source, "PostageDemo");
using var stream = new MemoryStream();
var emitResult = compilation.Emit(stream);
LessonConsole.Result("Roslyn emit succeeded", emitResult.Success);
if (!emitResult.Success)
{
    foreach (var diagnostic in emitResult.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error))
    {
        LessonConsole.Bullet(Display.Diagnostic(diagnostic));
    }
}

stream.Position = 0;
var assembly = Assembly.Load(stream.ToArray());
var postage = assembly.GetType("Shipping.Postage")!;
var method = postage.GetMethod("GramsToOunces")!;
var body = method.GetMethodBody()!;

LessonConsole.Section("What Roslyn wrote");
LessonConsole.Result("assembly", assembly.GetName().Name);
LessonConsole.Result("IL bytes", body.GetILAsByteArray()!.Length);
LessonConsole.Result("max stack", body.MaxStackSize);
LessonConsole.Result("native code in the file", "no - IL and metadata only");

LessonConsole.Section("What the runtime did when asked");
RuntimeHelpers.PrepareMethod(method.MethodHandle);
var entryPoint = method.MethodHandle.GetFunctionPointer();
LessonConsole.Result("native entry point ready", entryPoint != IntPtr.Zero);
LessonConsole.Result("invocation result", method.Invoke(null, [500]));

var totalMethod = postage.GetMethod("TotalGrams")!;
RuntimeHelpers.PrepareMethod(totalMethod.MethodHandle);
var totalEntryPoint = totalMethod.MethodHandle.GetFunctionPointer();
LessonConsole.Result("second native entry point ready", totalEntryPoint != IntPtr.Zero);
int[] weights = [100, 250, 50];
LessonConsole.Result("second invocation result", totalMethod.Invoke(null, [weights]));
LessonConsole.Note("Roslyn never saw a CPU. RyuJIT turned the IL into native code for this machine when the method was prepared.");
