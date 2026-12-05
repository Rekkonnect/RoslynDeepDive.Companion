using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Red-green architecture: the public view and the cached wrappers");

//lang=C#
const string source = """
namespace Batch;

public sealed class Job
{
    public int RetryLimit { get; init; } = 3;

    public bool CanRetry(int attempt) => attempt < RetryLimit;
}
""";

var tree = CompilationFactory.Parse(source);
var root = tree.GetRoot();
var secondRoot = tree.GetRoot();

LessonConsole.Section("Red nodes are cached per tree");
LessonConsole.Result("root is the same instance", ReferenceEquals(root, secondRoot));
var job1 = root.DescendantNodes().OfType<ClassDeclarationSyntax>().Single();
var job2 = root.DescendantNodes().OfType<ClassDeclarationSyntax>().Single();
LessonConsole.Result("class wrapper is the same instance", ReferenceEquals(job1, job2));
LessonConsole.Result("public root type", root.GetType().Name);
LessonConsole.Result("SyntaxNode is public", typeof(SyntaxNode).IsPublic);

LessonConsole.Section("Parent links complete the view");
var retryToken = root.DescendantTokens().Last(token => token.Text == "RetryLimit");
LessonConsole.Result("token", retryToken.Kind());
LessonConsole.Result("parent", retryToken.Parent?.Kind().ToString() ?? "none");
LessonConsole.Result("ancestors", string.Join(" -> ", retryToken.Parent!.AncestorsAndSelf().Select(node => node.Kind().ToString())));

LessonConsole.Section("A second parse shares the syntax, not the wrappers");
var reparsed = CompilationFactory.Parse(source);
var reparsedRoot = reparsed.GetRoot();
LessonConsole.Result("second tree is a new instance", !ReferenceEquals(tree, reparsed));
LessonConsole.Result("second root is a new instance", !ReferenceEquals(root, reparsedRoot));
LessonConsole.Result("trees are equivalent", root.IsEquivalentTo(reparsedRoot));

LessonConsole.Section("The green side");
var greenType = typeof(SyntaxNode).Assembly.GetType("Microsoft.CodeAnalysis.GreenNode");
LessonConsole.Result("green type found", greenType is not null);
LessonConsole.Result("green type public", greenType is null ? "not exposed" : greenType.IsPublic);
LessonConsole.Note("Green nodes are internal data; red nodes are the public, lazily created and cached wrappers.");
