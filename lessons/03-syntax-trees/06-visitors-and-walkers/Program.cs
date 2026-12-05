using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Visitors and walkers: three ways to find outbound calls");

//lang=C#
const string source = """
using System;

namespace Notifications;

public sealed class Notifier
{
    public void Send(string recipient)
    {
        Console.WriteLine("preparing");
        Action later = () => Console.WriteLine(recipient);
        later();
        Console.WriteLine("sent");
    }
}
""";

var tree = CompilationFactory.Parse(source);
var root = tree.GetRoot();

LessonConsole.Section("Traversal by query");
var byQuery = root.DescendantNodes().OfType<InvocationExpressionSyntax>().ToArray();
LessonConsole.Result("invocations", byQuery.Length);

LessonConsole.Section("A walker with default traversal");
var allWalker = new AllCallsWalker();
allWalker.Visit(root);
LessonConsole.Result("invocations", allWalker.Calls.Count);
LessonConsole.Result("calls", string.Join(", ", allWalker.Calls));

LessonConsole.Section("A walker that stops at lambdas");
var shallowWalker = new ShallowCallsWalker();
shallowWalker.Visit(root);
LessonConsole.Result("invocations", shallowWalker.Calls.Count);
LessonConsole.Result("calls", string.Join(", ", shallowWalker.Calls));

LessonConsole.Section("A visitor is dispatch, not traversal");
var visitor = new CallVisitor();
visitor.Visit(root);
LessonConsole.Result("visiting only the root", visitor.Calls.Count);
foreach (var node in root.DescendantNodes())
{
    visitor.Visit(node);
}

LessonConsole.Result("visiting every node", visitor.Calls.Count);
LessonConsole.Note("The walker descends by default; the visitor only handles the node it is given.");

sealed class AllCallsWalker : CSharpSyntaxWalker
{
    public List<string> Calls { get; } = [];

    public override void VisitInvocationExpression(InvocationExpressionSyntax node)
    {
        Calls.Add(node.Expression.ToString());
        base.VisitInvocationExpression(node);
    }
}

sealed class ShallowCallsWalker : CSharpSyntaxWalker
{
    public List<string> Calls { get; } = [];

    public override void VisitInvocationExpression(InvocationExpressionSyntax node)
    {
        Calls.Add(node.Expression.ToString());
        base.VisitInvocationExpression(node);
    }

    public override void VisitSimpleLambdaExpression(SimpleLambdaExpressionSyntax node)
    {
    }

    public override void VisitParenthesizedLambdaExpression(ParenthesizedLambdaExpressionSyntax node)
    {
    }
}

sealed class CallVisitor : CSharpSyntaxVisitor
{
    public List<string> Calls { get; } = [];

    public override void VisitInvocationExpression(InvocationExpressionSyntax node)
    {
        Calls.Add(node.Expression.ToString());
    }
}
