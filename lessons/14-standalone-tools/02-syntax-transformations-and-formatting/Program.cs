using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Transformations and formatting: keeping the developer's text");

//lang=C#
var source = """
public sealed class InvoiceCalculator
{
    public decimal Calculate(decimal subtotal)
    {
        return
            /* tax step */
            ApplyTax /* done */ (subtotal);
    }

    private decimal ApplyTax(decimal amount) => amount * 1.2m;
}
""";

var tree = CompilationFactory.Parse(source);
var root = tree.GetRoot();

var preserved = new MethodRenameRewriter("ApplyTax", "AddTax", keepTrivia: true)
    .Visit(root)?.ToFullString() ?? string.Empty;
var naive = new MethodRenameRewriter("ApplyTax", "AddTax", keepTrivia: false)
    .Visit(root)?.ToFullString() ?? string.Empty;

LessonConsole.Section("Trivia-preserving rewrite");
LessonConsole.Code(preserved);

LessonConsole.Section("Same rewrite without the token's trivia");
LessonConsole.Code(naive);

LessonConsole.Section("What survived");
LessonConsole.Result("leading comment", preserved.Contains("/* tax step */"));
LessonConsole.Result("trailing comment", preserved.Contains("/* done */"));
LessonConsole.Result("naive leading comment", naive.Contains("/* tax step */"));
LessonConsole.Result("naive trailing comment", naive.Contains("/* done */"));
LessonConsole.Result("indentation preserved", preserved.Contains("\n            AddTax"));
LessonConsole.Note("ToFullString writes every token's leading and trailing trivia.");
LessonConsole.Note("Carry the old token's trivia when building the replacement identifier.");

file sealed class MethodRenameRewriter(string oldName, string newName, bool keepTrivia) : CSharpSyntaxRewriter
{
    public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node)
    {
        if (node.Identifier.Text == oldName)
        {
            node = node.WithIdentifier(CreateIdentifier(node.Identifier));
        }

        return base.VisitMethodDeclaration(node);
    }

    public override SyntaxNode? VisitIdentifierName(IdentifierNameSyntax node)
    {
        if (node.Identifier.Text == oldName)
        {
            return node.WithIdentifier(CreateIdentifier(node.Identifier));
        }

        return base.VisitIdentifierName(node);
    }

    private SyntaxToken CreateIdentifier(SyntaxToken original) =>
        keepTrivia
            ? SyntaxFactory.Identifier(original.LeadingTrivia, newName, original.TrailingTrivia)
            : SyntaxFactory.Identifier(newName);
}
