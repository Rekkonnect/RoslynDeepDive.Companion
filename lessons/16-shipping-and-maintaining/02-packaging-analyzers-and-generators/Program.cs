using System;
using System.Collections.Generic;
using System.Linq;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Packaging analyzers: checking the layout inside a nupkg");

var brokenLayout = """
analyzers/dotnet/cs/Contoso.SqlGuard.dll
analyzers/dotnet/cs/Contoso.SqlGuard.pdb
lib/netstandard2.0/Contoso.SqlGuard.Runtime.dll
tools/Contoso.SqlGuard.Cli.dll
docs/README.md
analyzers/dotnet/cs/Contoso.SqlGuard.dll
""";

var correctedLayout = """
analyzers/dotnet/cs/Contoso.SqlGuard.dll
analyzers/dotnet/cs/Contoso.SqlGuard.pdb
analyzers/dotnet/cs/AnalyzerReleases.Shipped.md
analyzers/dotnet/cs/AnalyzerReleases.Unshipped.md
docs/README.md
""";

LessonConsole.Section("Broken layout");
ShowIssues(InspectPackageLayout(brokenLayout));

LessonConsole.Section("Corrected layout");
ShowIssues(InspectPackageLayout(correctedLayout));

LessonConsole.Note("The compiler loads analyzers only from analyzers/dotnet/<language>/.");
LessonConsole.Note("A DLL under lib/ becomes a normal reference, not a running analyzer.");
LessonConsole.Note("The release files belong beside the analyzer, not at the package root.");

static void ShowIssues(IReadOnlyList<string> issues)
{
    if (issues.Count == 0)
    {
        LessonConsole.Result("result", "layout ok");
        return;
    }

    foreach (var issue in issues)
    {
        LessonConsole.Bullet(issue);
    }
}

static IReadOnlyList<string> InspectPackageLayout(string entries)
{
    var paths = entries
        .Split('\n')
        .Select(line => line.Trim())
        .Where(line => line.Length > 0)
        .ToArray();

    var issues = new List<string>();
    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    var analyzerAssemblies = 0;

    foreach (var path in paths)
    {
        if (!seen.Add(path))
        {
            issues.Add($"duplicate-entry:{path}");
            continue;
        }

        if (!path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        {
            continue;
        }

        if (path.StartsWith("analyzers/", StringComparison.OrdinalIgnoreCase))
        {
            analyzerAssemblies++;
        }
        else if (path.StartsWith("lib/", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add($"lib-assembly:{path}");
        }
        else
        {
            issues.Add($"unreachable-assembly:{path}");
        }
    }

    var hasReleaseFile = paths.Any(path =>
        path.StartsWith("analyzers/", StringComparison.OrdinalIgnoreCase) &&
        (path.EndsWith("AnalyzerReleases.Shipped.md", StringComparison.OrdinalIgnoreCase) ||
         path.EndsWith("AnalyzerReleases.Unshipped.md", StringComparison.OrdinalIgnoreCase)));

    if (analyzerAssemblies > 0 && !hasReleaseFile)
    {
        issues.Add("release-tracking-missing");
    }

    return issues;
}
