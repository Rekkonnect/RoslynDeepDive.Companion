using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Escaping exceptions: following throws through a call graph");

//lang=C#
var source = """
using System;
using System.Net.Http;

public class PaymentGateway
{
    public void ProcessPayment(decimal amount)
    {
        Validate(amount);
        Charge(amount);
        Audit(amount, 2);

        try
        {
            Refund(amount);
        }
        catch (HttpRequestException)
        {
        }
    }

    private void Validate(decimal amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }
    }

    private void Charge(decimal amount)
    {
        try
        {
            if (amount > 10000)
            {
                throw new InvalidOperationException("Limit exceeded");
            }
        }
        catch (InvalidOperationException)
        {
        }

        Notify(amount);
    }

    private void Audit(decimal amount, int depth)
    {
        if (depth == 0)
        {
            throw new InvalidOperationException("Audit depth exhausted");
        }

        Audit(amount, depth - 1);
    }

    private void Refund(decimal amount)
    {
        if (amount > 5000)
        {
            throw new TimeoutException("Refund service timed out");
        }

        if (amount > 1000)
        {
            throw new HttpRequestException("Refund endpoint rejected the request");
        }
    }

    protected virtual void Notify(decimal amount)
    {
    }
}

public sealed class AuditGateway : PaymentGateway
{
    protected override void Notify(decimal amount)
    {
        throw new NotSupportedException("Audit notifications are not configured");
    }
}
""";

var (compilation, tree) = CompilationFactory.CreateWithTree(source, "PaymentsDemo");
var model = compilation.GetSemanticModel(tree);
var sourceErrors = compilation.GetDiagnostics()
    .Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
if (sourceErrors > 0)
{
    throw new InvalidOperationException($"The demo source has {sourceErrors} errors.");
}

var target = tree.GetRoot()
    .DescendantNodes()
    .OfType<MethodDeclarationSyntax>()
    .Select(method => model.GetDeclaredSymbol(method))
    .OfType<IMethodSymbol>()
    .FirstOrDefault(method => method.Name == "ProcessPayment")
    ?? throw new InvalidOperationException("ProcessPayment was not found.");

var finder = new LeakFinder(compilation, model);
var leaks = finder.Find(target);

LessonConsole.Section("Escapes from ProcessPayment");
LessonConsole.Result("count", leaks.Count);
foreach (var leak in leaks)
{
    LessonConsole.Bullet($"{leak.TypeName}@{leak.Origin}");
}

LessonConsole.Result("methods analyzed", finder.AnalyzedMethods);
LessonConsole.Note("The catch in Charge handles its InvalidOperationException.");
LessonConsole.Note("The catch around Refund handles HttpRequestException only.");
LessonConsole.Note("Notify is virtual, so the override in AuditGateway contributes its throw.");
LessonConsole.Note("The recursion in Audit stops when the method is already on the path.");

file sealed record ExceptionLeak(ITypeSymbol Type, string Origin, int Position)
{
    public string TypeName => Type.ToDisplayString();
}

file sealed class LeakFinder(Compilation compilation, SemanticModel model)
{
    private readonly Compilation _compilation = compilation;
    private readonly SemanticModel _model = model;
    private readonly HashSet<ISymbol> _analyzed = [with(SymbolEqualityComparer.Default)];

    public int AnalyzedMethods => _analyzed.Count;

    public IReadOnlyList<ExceptionLeak> Find(IMethodSymbol entry)
    {
        var leaks = new List<ExceptionLeak>();
        Scan(entry, leaks, [with(SymbolEqualityComparer.Default)]);

        return [.. leaks
            .GroupBy(leak => (leak.TypeName, leak.Origin))
            .Select(group => group.OrderBy(leak => leak.Position).First())
            .OrderBy(leak => leak.Origin, StringComparer.Ordinal)
            .ThenBy(leak => leak.TypeName, StringComparer.Ordinal)];
    }

    private void Scan(
        IMethodSymbol method,
        List<ExceptionLeak> leaks,
        HashSet<ISymbol> path)
    {
        if (!path.Add(method))
        {
            return;
        }

        _analyzed.Add(method);

        if (BodyOf(method) is { } body)
        {
            foreach (var throwOperation in body.Descendants().OfType<IThrowOperation>())
            {
                if (RunsLater(throwOperation, body))
                {
                    continue;
                }

                var thrown = ExceptionTypeOf(throwOperation);
                if (thrown is null || IsCaughtHere(throwOperation, thrown))
                {
                    continue;
                }

                leaks.Add(new ExceptionLeak(thrown, ThrowSite(method), throwOperation.Syntax.SpanStart));
            }

            foreach (var invocation in body.Descendants().OfType<IInvocationOperation>())
            {
                if (RunsLater(invocation, body))
                {
                    continue;
                }

                FollowCall(invocation.TargetMethod, invocation, leaks, path);
            }

            foreach (var creation in body.Descendants().OfType<IObjectCreationOperation>())
            {
                if (RunsLater(creation, body) ||
                    creation.Constructor is null ||
                    creation.Constructor.DeclaringSyntaxReferences.Length == 0)
                {
                    continue;
                }

                FollowCall(creation.Constructor, creation, leaks, path);
            }
        }

        path.Remove(method);
    }

    private void FollowCall(
        IMethodSymbol called,
        IOperation callSite,
        List<ExceptionLeak> leaks,
        HashSet<ISymbol> path)
    {
        var inner = new List<ExceptionLeak>();
        foreach (var target in DispatchCandidates(called))
        {
            Scan(target, inner, path);
        }

        foreach (var leak in inner)
        {
            if (!IsCaughtHere(callSite, leak.Type))
            {
                leaks.Add(leak);
            }
        }
    }

    private static bool IsCaughtHere(IOperation anchor, ITypeSymbol thrown)
    {
        for (var current = anchor.Parent; current is not null; current = current.Parent)
        {
            if (current is not ITryOperation tryOperation)
            {
                continue;
            }

            if (IsWithin(tryOperation.Finally, anchor) ||
                tryOperation.Catches.Any(catchClause => IsWithin(catchClause.Handler, anchor)))
            {
                continue;
            }

            foreach (var catchClause in tryOperation.Catches)
            {
                if (catchClause.Filter is null &&
                    IsAssignableTo(thrown, catchClause.ExceptionType))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static ITypeSymbol? ExceptionTypeOf(IThrowOperation throwOperation)
    {
        var operand = throwOperation.Exception;
        while (operand is IConversionOperation conversion)
        {
            operand = conversion.Operand;
        }

        if (operand?.Type is not null)
        {
            return operand.Type;
        }

        for (var current = throwOperation.Parent; current is not null; current = current.Parent)
        {
            if (current is ICatchClauseOperation catchClause)
            {
                return catchClause.ExceptionType;
            }
        }

        return null;
    }

    private IEnumerable<IMethodSymbol> DispatchCandidates(IMethodSymbol called)
    {
        yield return called;

        foreach (var type in SourceTypes())
        {
            foreach (var member in type.GetMembers().OfType<IMethodSymbol>())
            {
                for (var overridden = member.OverriddenMethod;
                     overridden is not null;
                     overridden = overridden.OverriddenMethod)
                {
                    if (SymbolEqualityComparer.Default.Equals(overridden, called))
                    {
                        yield return member;
                        break;
                    }
                }
            }
        }
    }

    private IOperation? BodyOf(IMethodSymbol method)
    {
        foreach (var reference in method.DeclaringSyntaxReferences)
        {
            var operation = _model.GetOperation(reference.GetSyntax());
            if (operation is IMethodBodyOperation or IConstructorBodyOperation)
            {
                return operation;
            }
        }

        return null;
    }

    private static bool RunsLater(IOperation operation, IOperation body)
    {
        for (var current = operation.Parent;
             current is not null && current != body;
             current = current.Parent)
        {
            if (current is ILocalFunctionOperation or IAnonymousFunctionOperation)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsWithin(IOperation? container, IOperation operation)
    {
        if (container is null)
        {
            return false;
        }

        for (var current = operation.Parent; current is not null; current = current.Parent)
        {
            if (current == container)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAssignableTo(ITypeSymbol type, ITypeSymbol candidate)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, candidate))
            {
                return true;
            }
        }

        return false;
    }

    private static string ThrowSite(IMethodSymbol method) =>
        method.MethodKind == MethodKind.Constructor
            ? method.ContainingType.Name
            : method.Name;

    private IEnumerable<INamedTypeSymbol> SourceTypes()
    {
        var pending = new Stack<INamespaceOrTypeSymbol>();
        pending.Push(_compilation.Assembly.GlobalNamespace);

        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (current is INamedTypeSymbol named)
            {
                yield return named;
            }

            foreach (var member in current.GetMembers().OfType<INamespaceOrTypeSymbol>())
            {
                pending.Push(member);
            }
        }
    }
}
