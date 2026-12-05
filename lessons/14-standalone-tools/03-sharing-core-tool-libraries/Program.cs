using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Sharing core tool libraries: one helper, two tools");

//lang=C#
var source = """
public sealed class StorageOptions
{
    public string RootPath { get; set; } = "data";
    public int CacheSeconds { get; set; } = 60;
}
""";

var sharedLibrary = new RewriteLibrary("Contoso.Roslyn.Tools", "2.1.0");
var cli = new MigrationTool("migrate-cli", sharedLibrary);
var editor = new MigrationTool("editor-preview", sharedLibrary);
var copiedLibrary = new RewriteLibrary("Contoso.Roslyn.Tools.Copy", "1.4.0", isStaleCopy: true);
var legacy = new MigrationTool("legacy-copy", copiedLibrary);

var cliOutput = cli.Rewrite(source);
var editorOutput = editor.Rewrite(source);
var legacyOutput = legacy.Rewrite(source);

LessonConsole.Section("Two tools, one library");
LessonConsole.Result(cli.Name, $"{cli.LibraryName} {cli.LibraryVersion}");
LessonConsole.Result(editor.Name, $"{editor.LibraryName} {editor.LibraryVersion}");
LessonConsole.Result("same result", cliOutput == editorOutput);
LessonConsole.Result("new key present", cliOutput.Contains("CacheTimeout"));
LessonConsole.Result("old key present", cliOutput.Contains("CacheSeconds"));

LessonConsole.Section("A copied helper drifts");
LessonConsole.Result(legacy.Name, $"{legacy.LibraryName} {legacy.LibraryVersion}");
LessonConsole.Result("same result as shared", cliOutput == legacyOutput);
LessonConsole.Result("stale key present", legacyOutput.Contains("CacheTimeoutSeconds"));

LessonConsole.Section("Shared rewrite");
LessonConsole.Code(cliOutput);

LessonConsole.Note("A library has one version, one test suite and one place to fix a bug.");
LessonConsole.Note("A copied helper keeps its own target name and its own release schedule.");

file sealed class MigrationTool(string name, RewriteLibrary library)
{
    public string Name { get; } = name;

    public string LibraryName => library.Name;

    public string LibraryVersion => library.Version;

    public string Rewrite(string source) => library.Rewrite(source);
}

file sealed class RewriteLibrary(string name, string version, bool isStaleCopy = false)
{
    public string Name { get; } = name;

    public string Version { get; } = version;

    public string Rewrite(string source)
    {
        var root = CompilationFactory.Parse(source).GetRoot();
        var target = isStaleCopy ? "CacheTimeoutSeconds" : "CacheTimeout";
        var rewritten = new KeyRenamer("CacheSeconds", target).Visit(root) ?? root;
        return rewritten.NormalizeWhitespace(eol: "\n").ToFullString();
    }

    private sealed class KeyRenamer(string oldName, string newName) : CSharpSyntaxRewriter
    {
        public override SyntaxNode? VisitPropertyDeclaration(PropertyDeclarationSyntax node)
        {
            if (node.Identifier.Text == oldName)
            {
                node = node.WithIdentifier(SyntaxFactory.Identifier(
                    node.Identifier.LeadingTrivia,
                    newName,
                    node.Identifier.TrailingTrivia));
            }

            return base.VisitPropertyDeclaration(node);
        }

        public override SyntaxNode? VisitIdentifierName(IdentifierNameSyntax node)
        {
            if (node.Identifier.Text == oldName)
            {
                return node.WithIdentifier(SyntaxFactory.Identifier(
                    node.Identifier.LeadingTrivia,
                    newName,
                    node.Identifier.TrailingTrivia));
            }

            return base.VisitIdentifierName(node);
        }
    }
}
