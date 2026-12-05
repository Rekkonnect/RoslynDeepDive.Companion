using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Syntax rewriters: migrating null checks to pattern form");

//lang=C#
const string source = """
namespace Accounts;

public sealed class AccountValidator
{
    public bool IsUsable(Account? account)
    {
        if (account == null)
        {
            return false;
        }

        if (account.Email != null && account.Email.Length > 3)
        {
            return true;
        }

        return account.Name != null;
    }
}

public sealed class Account
{
    public string? Name { get; init; }

    public string? Email { get; init; }
}
""";

var tree = CompilationFactory.Parse(source);
var root = tree.GetRoot();
var rewriter = new NullCheckRewriter();
var rewritten = rewriter.Visit(root)!;

LessonConsole.Section("Before");
LessonConsole.Code(source);

LessonConsole.Section("After");
LessonConsole.Code(rewritten.NormalizeWhitespace(eol: "\n").ToFullString());

LessonConsole.Result("checks rewritten", rewriter.Rewrites);
LessonConsole.Result("original tree still has == null", root.ToFullString().Contains("== null", StringComparison.Ordinal));
LessonConsole.Note("The rewriter builds a new tree; the old root is unchanged and can still be read by another feature.");

sealed class NullCheckRewriter : CSharpSyntaxRewriter
{
    public int Rewrites { get; private set; }

    public override SyntaxNode? VisitBinaryExpression(BinaryExpressionSyntax node)
    {
        var updated = (BinaryExpressionSyntax)base.VisitBinaryExpression(node)!;
        if (!updated.IsKind(SyntaxKind.EqualsExpression)
            && !updated.IsKind(SyntaxKind.NotEqualsExpression))
        {
            return updated;
        }

        var rightIsNull = updated.Right.IsKind(SyntaxKind.NullLiteralExpression);
        var leftIsNull = updated.Left.IsKind(SyntaxKind.NullLiteralExpression);
        if (!rightIsNull && !leftIsNull)
        {
            return updated;
        }

        var operand = rightIsNull ? updated.Left : updated.Right;
        var nullPattern = SyntaxFactory.ConstantPattern(
            SyntaxFactory.LiteralExpression(
                SyntaxKind.NullLiteralExpression,
                SyntaxFactory.Token(SyntaxKind.NullKeyword)));
        PatternSyntax pattern = updated.IsKind(SyntaxKind.NotEqualsExpression)
            ? SyntaxFactory.UnaryPattern(SyntaxFactory.Token(SyntaxKind.NotKeyword), nullPattern)
            : nullPattern;

        Rewrites++;
        return SyntaxFactory.IsPatternExpression(operand.WithoutTrivia(), pattern)
            .WithTriviaFrom(updated);
    }
}
