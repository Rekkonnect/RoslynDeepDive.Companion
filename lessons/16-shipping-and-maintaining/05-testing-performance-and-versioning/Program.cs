using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Testing, performance and versioning: keeping a rule honest");

//lang=C#
var source = """
using System;

public sealed class ReportScheduler
{
    public DateTime NextRun()
    {
        return DateTime.Now.AddMinutes(5);
    }

    public DateTime LastRun()
    {
        return DateTime.UtcNow;
    }

    public DateTime Deadline()
    {
        return DateTime.Now.AddDays(1);
    }
}
""";

var tree = CompilationFactory.Parse(source);
var walker = new DateTimeNowWalker();
walker.Visit(tree.GetRoot());

LessonConsole.Section("Current source");
LessonConsole.Result("findings", walker.Findings.Count);
foreach (var finding in walker.Findings)
{
    LessonConsole.Bullet($"{finding.Id} at {Display.Location(finding.Location)}");
}

LessonConsole.Result("syntax nodes visited", walker.NodesVisited);
LessonConsole.Note("The node count is a deterministic work proxy; real timing needs a benchmark.");

var releases = new[]
{
    new Release("1.0.0", [new RuleState("LAB1001", "warning")]),
    new Release("2.0.0", [new RuleState("LAB1002", "warning")]),
    new Release("2.1.0", [new RuleState("LAB1002", "warning"), new RuleState("LAB1003", "info")]),
    new Release("3.0.0", [new RuleState("LAB1002", "error"), new RuleState("LAB1003", "info")]),
};

LessonConsole.Section("Release history");
foreach (var change in CompareReleases(releases))
{
    LessonConsole.Bullet(change);
}

var shipped = new HashSet<string>(StringComparer.Ordinal) { "LAB1001", "LAB1002" };
var unshipped = new HashSet<string>(StringComparer.Ordinal) { "LAB1003" };
var currentRules = releases[^1].Rules.Select(rule => rule.Id).ToHashSet(StringComparer.Ordinal);
var tracked = shipped.Concat(unshipped).ToHashSet(StringComparer.Ordinal);

LessonConsole.Section("Release tracking");
LessonConsole.Result("shipped", string.Join(", ", shipped.OrderBy(id => id, StringComparer.Ordinal)));
LessonConsole.Result("unshipped", string.Join(", ", unshipped.OrderBy(id => id, StringComparer.Ordinal)));
LessonConsole.Result("every current rule tracked", currentRules.IsSubsetOf(tracked));
LessonConsole.Result("every untracked rule current", unshipped.IsSubsetOf(currentRules));
LessonConsole.Note("Changing an ID or default severity is a breaking change for consumers.");
LessonConsole.Note("A new rule starts in AnalyzerReleases.Unshipped.md and moves on release.");

static IEnumerable<string> CompareReleases(IReadOnlyList<Release> releases)
{
    for (var i = 1; i < releases.Count; i++)
    {
        var previous = releases[i - 1];
        var current = releases[i];
        var previousRules = previous.Rules.ToDictionary(rule => rule.Id, StringComparer.Ordinal);
        var currentRules = current.Rules.ToDictionary(rule => rule.Id, StringComparer.Ordinal);
        var removed = previousRules.Keys.Except(currentRules.Keys, StringComparer.Ordinal).ToArray();
        var added = currentRules.Keys.Except(previousRules.Keys, StringComparer.Ordinal).ToArray();

        if (removed.Length > 0 || added.Length > 0)
        {
            yield return removed.Length > 0 && added.Length > 0
                ? $"breaking {previous.Version} -> {current.Version}: IDs changed ({string.Join(", ", removed)} -> {string.Join(", ", added)})"
                : $"minor {previous.Version} -> {current.Version}: added {string.Join(", ", added)}";
        }

        foreach (var id in previousRules.Keys.Intersect(currentRules.Keys, StringComparer.Ordinal))
        {
            if (previousRules[id].Severity != currentRules[id].Severity)
            {
                yield return $"breaking {previous.Version} -> {current.Version}: {id} severity {previousRules[id].Severity} -> {currentRules[id].Severity}";
            }
        }
    }
}

file sealed record RuleState(string Id, string Severity);

file sealed record Release(string Version, RuleState[] Rules);

file sealed class DateTimeNowWalker : CSharpSyntaxWalker
{
    public static readonly DiagnosticDescriptor Rule = new(
        "LAB1002",
        "Use DateTimeOffset.UtcNow",
        "Use DateTimeOffset.UtcNow instead of DateTime.Now",
        "Reliability",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public List<Diagnostic> Findings { get; } = [];

    public int NodesVisited { get; private set; }

    public override void Visit(SyntaxNode? node)
    {
        if (node is not null)
        {
            NodesVisited++;
        }

        base.Visit(node);
    }

    public override void VisitMemberAccessExpression(MemberAccessExpressionSyntax node)
    {
        if (node.Expression is IdentifierNameSyntax expression &&
            expression.Identifier.Text == "DateTime" &&
            node.Name.Identifier.Text == "Now")
        {
            Findings.Add(Diagnostic.Create(Rule, node.GetLocation()));
        }

        base.VisitMemberAccessExpression(node);
    }
}
