using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Syntax visitors: one method per node, one fingerprint per expression");

var expressions = new[]
{
    "price * (1 + taxRate)",
    "(price * (1 + taxRate))",
    "GetDiscount(customer) + shipping",
    "-amount",
    "new Widget()",
    "price *",
};

var visitor = new FingerprintVisitor();
foreach (var text in expressions)
{
    var expression = SyntaxFactory.ParseExpression(text);
    string result;
    if (expression.ContainsDiagnostics)
    {
        result = "invalid";
    }
    else
    {
        try
        {
            result = visitor.Visit(expression) ?? "unsupported";
        }
        catch (NotSupportedException)
        {
            result = "unsupported";
        }
    }

    LessonConsole.Result(text, result);
}

sealed class FingerprintVisitor : CSharpSyntaxVisitor<string>
{
    public override string VisitLiteralExpression(LiteralExpressionSyntax node) => node.Token.Text;

    public override string VisitIdentifierName(IdentifierNameSyntax node) => node.Identifier.Text;

    public override string VisitBinaryExpression(BinaryExpressionSyntax node) =>
        $"({node.OperatorToken.Text} {Render(node.Left)} {Render(node.Right)})";

    public override string VisitPrefixUnaryExpression(PrefixUnaryExpressionSyntax node) =>
        $"({node.OperatorToken.Text} {Render(node.Operand)})";

    public override string VisitParenthesizedExpression(ParenthesizedExpressionSyntax node) =>
        $"(paren {Render(node.Expression)})";

    public override string VisitMemberAccessExpression(MemberAccessExpressionSyntax node) =>
        $"(member {Render(node.Expression)} {node.Name.Identifier.Text})";

    public override string VisitInvocationExpression(InvocationExpressionSyntax node) =>
        $"(call {Render(node.Expression)} [{string.Join(" ", node.ArgumentList.Arguments.Select(argument => Render(argument.Expression)))}])";

    public override string DefaultVisit(SyntaxNode node) =>
        throw new NotSupportedException(node.Kind().ToString());

    private string Render(SyntaxNode node) =>
        Visit(node) ?? throw new NotSupportedException(node.Kind().ToString());
}
