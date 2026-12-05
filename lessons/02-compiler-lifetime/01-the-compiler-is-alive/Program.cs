using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("The compiler is alive: a three-snapshot editing session");

//lang=C#
const string moneySource = """
namespace Ledger;

public readonly record struct Money(decimal Amount, string Currency)
{
    public Money Add(Money other) => this with { Amount = Amount + other.Amount };
}
""";

//lang=C#
const string walletV1 = """
namespace Ledger;

public sealed class Wallet
{
    public Money Balance { get; private set; } = new(0m, "USD");

    public void Deposit(Money amount) => Balance = amount.Plus(Balance);
}
""";

//lang=C#
const string walletV2 = """
namespace Ledger;

public sealed class Wallet
{
    public Money Balance { get; private set; } = new(0m, "USD");

    public void Deposit(Money amount) => Balance = amount.Add(Balance);
}
""";

//lang=C#
const string walletV3 = """
namespace Ledger;

public sealed class Wallet
{
    public Money Balance { get; private set; } = new(0m, "USD");

    public void Deposit(Money amount) => Balance = amount.Add(Balance);

    public bool CanCover(Money amount) => Balance.Amount >= amount.Amount;
}
""";

var moneyTree = CompilationFactory.Parse(moneySource);
var wallet1 = CompilationFactory.Parse(walletV1);
Compilation snapshot1 = CompilationFactory.Create([moneyTree, wallet1], "LedgerSnapshot1");

LessonConsole.Section("Snapshot 1: the call does not resolve");
var (Errors, Methods) = Report(snapshot1, wallet1, "Plus");

var wallet2 = CompilationFactory.Parse(walletV2);
var snapshot2 = snapshot1.ReplaceSyntaxTree(wallet1, wallet2);

LessonConsole.Section("Snapshot 2: one edit repairs the call");
var second = Report(snapshot2, wallet2, "Add");

var wallet3 = CompilationFactory.Parse(walletV3);
var snapshot3 = snapshot2.ReplaceSyntaxTree(wallet2, wallet3);

LessonConsole.Section("Snapshot 3: a new capability");
var third = Report(snapshot3, wallet3, "Add");

LessonConsole.Section("What stayed alive");
LessonConsole.Result("Money tree reused by the newest snapshot",
    snapshot3.SyntaxTrees.Any(tree => ReferenceEquals(tree, moneyTree)));
LessonConsole.Result("snapshot 1 error count now", Errors);
LessonConsole.Result("snapshot 2 method count now", second.Methods);
LessonConsole.Result("snapshot 3 method count", third.Methods);
LessonConsole.Note("Each edit produced a new compilation; the earlier snapshots still answer about the code as it was.");

static (int Errors, int Methods) Report(Compilation compilation, SyntaxTree tree, string memberName)
{
    var wallet = tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>()
        .Single(c => c.Identifier.Text == "Wallet");
    var model = compilation.GetSemanticModel(tree);
    var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
    var methods = model.GetDeclaredSymbol(wallet) is not INamedTypeSymbol walletSymbol
        ? 0
        : walletSymbol.GetMembers().OfType<IMethodSymbol>().Count(m => m.MethodKind == MethodKind.Ordinary);

    LessonConsole.Result("errors", errors.Length);
    if (errors.Length > 0)
    {
        LessonConsole.Result("first error", errors[0].Id);
    }

    LessonConsole.Result("wallet methods", methods);

    var call = tree.GetRoot().DescendantNodes().OfType<MemberAccessExpressionSyntax>()
        .First(m => m.Name.Identifier.Text == memberName);
    var symbol = model.GetSymbolInfo(call).Symbol;
    LessonConsole.Result($"call to {memberName}", symbol is null ? "unresolved" : Display.Symbol(symbol));

    return (errors.Length, methods);
}
