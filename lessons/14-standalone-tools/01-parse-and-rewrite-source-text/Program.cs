using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Parse and rewrite: migrating a configuration key");

//lang=C#
var source = """
public sealed class RetryOptions
{
    public int TimeoutMs { get; set; } = 5000;

    public bool IsExpired(int elapsedMs) => elapsedMs > TimeoutMs;
}
""";

var tree = CompilationFactory.Parse(source);
var originalRoot = tree.GetRoot();
var rewrittenRoot = new PropertyRenameRewriter("TimeoutMs", "TimeoutMilliseconds")
    .Visit(originalRoot) ?? throw new InvalidOperationException("The rewriter returned no root.");

var rewrittenText = rewrittenRoot
    .NormalizeWhitespace(eol: "\n")
    .ToFullString();

LessonConsole.Section("Original");
LessonConsole.Code(source);

LessonConsole.Section("Rewritten");
LessonConsole.Code(rewrittenText);

var declarations = rewrittenRoot
    .DescendantNodes()
    .OfType<PropertyDeclarationSyntax>()
    .Count(property => property.Identifier.Text == "TimeoutMilliseconds");
var references = rewrittenRoot
    .DescendantNodes()
    .OfType<IdentifierNameSyntax>()
    .Count(name => name.Identifier.Text == "TimeoutMilliseconds");

LessonConsole.Section("What changed");
LessonConsole.Result("property declaration", declarations);
LessonConsole.Result("identifier references", references);
LessonConsole.Result("original tree untouched", originalRoot.ToFullString() == source);
LessonConsole.Note("The property name is a token; every use is an IdentifierNameSyntax.");
LessonConsole.Note("A production rename would bind these names with the semantic model.");

file sealed class PropertyRenameRewriter(string oldName, string newName) : CSharpSyntaxRewriter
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
