using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using RoslynDeepDive.Companion.Analyzers;
using Xunit;

namespace RoslynDeepDive.Companion.Analyzers.Tests;

public sealed class CompanionLabAnalyzerTests
{
    private const string Stub = """
        using RoslynDeepDive.Companion.Shared;

        namespace RoslynDeepDive.Companion.Shared
        {
            public static class LessonConsole
            {
                public static void Header(string title) { }
                public static void Result(string label, object value) { }
            }
        }

        class Lab
        {
            static void Main()
            {
        """;

    private static string Source(string body) => Stub + "\n" + body + "\n    }\n}\n";

    private static CSharpAnalyzerTest<CompanionLabAnalyzer, DefaultVerifier> Test(string body) =>
        new() { TestCode = Source(body) };

    [Fact]
    public async Task HappyPath_HasHeaderAndResult()
    {
        var test = Test("""
            LessonConsole.Header("title");
            LessonConsole.Result("result", 1);
            """);

        await test.RunAsync();
    }

    [Fact]
    public async Task MissingHeader_ReportsRdd0001()
    {
        var test = Test("""LessonConsole.Result("result", 1);""");
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult(CompanionLabAnalyzer.HeaderRule).WithLocation(1, 1));

        await test.RunAsync();
    }

    [Fact]
    public async Task MissingResult_ReportsRdd0002()
    {
        var test = Test("""LessonConsole.Header("title");""");
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult(CompanionLabAnalyzer.ResultRule).WithLocation(1, 1));

        await test.RunAsync();
    }

    [Fact]
    public async Task DirectConsole_ReportsRdd0003()
    {
        const string body = """
            LessonConsole.Header("title");
            LessonConsole.Result("result", 1);
            System.Console.WriteLine("bad");
            """;
        var source = Source(body);
        var test = new CSharpAnalyzerTest<CompanionLabAnalyzer, DefaultVerifier> { TestCode = source };
        var index = source.IndexOf("System.Console.WriteLine", StringComparison.Ordinal);
        var line = source.Take(index).Count(character => character == '\n') + 1;
        var column = index - source.LastIndexOf('\n', index - 1);
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult(CompanionLabAnalyzer.ConsoleRule)
                .WithLocation(line, column)
                .WithArguments("WriteLine"));

        await test.RunAsync();
    }

    [Fact]
    public async Task EmptyLab_ReportsBothMissingCalls()
    {
        var test = Test(string.Empty);
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult(CompanionLabAnalyzer.HeaderRule).WithLocation(1, 1));
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult(CompanionLabAnalyzer.ResultRule).WithLocation(1, 1));

        await test.RunAsync();
    }
}
