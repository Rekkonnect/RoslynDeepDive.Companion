using System;
using System.Collections.Generic;
using System.Linq;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Packing dependencies with a helper: filtering the copy-local set");

var copyLocal =
    """
    Contoso.KeyGen.dll
    Contoso.KeyGen.pdb
    Contoso.KeyGen.deps.json
    Humanizer.dll
    SmartFormat.dll
    System.Text.Json.dll
    System.Memory.dll
    System.Collections.Immutable.dll
    Microsoft.CodeAnalysis.dll
    Microsoft.CodeAnalysis.CSharp.dll
    Microsoft.CodeAnalysis.Workspaces.dll
    fr/Humanizer.resources.dll
    de/SmartFormat.resources.dll
    """
        .Split('\n')
        .Select(line => line.Trim())
        .Where(line => line.Length > 0)
        .ToArray();

var hostSupplied = new HashSet<string>(StringComparer.Ordinal)
{
    "Microsoft.CodeAnalysis",
    "Microsoft.CodeAnalysis.CSharp",
    "System.Collections.Immutable",
};

var extraSkips = new HashSet<string>(StringComparer.Ordinal)
{
    "Humanizer",
};

LessonConsole.Section("Full copy-local set");
PrintPlan(BuildPlan(copyLocal, hostSupplied, extraSkips, requireNoWorkspaces: true));

var cleaned = copyLocal
    .Where(path => !path.EndsWith("Microsoft.CodeAnalysis.Workspaces.dll", StringComparison.Ordinal))
    .ToArray();

LessonConsole.Section("Clean copy-local set");
PrintPlan(BuildPlan(cleaned, hostSupplied, extraSkips, requireNoWorkspaces: true));

LessonConsole.Note("The helper reads the runtime copy-local set, not the compile-time reference list.");
LessonConsole.Note("Satellite assemblies live in culture folders and are not packed beside the generator.");
LessonConsole.Note("The workspaces guard turns RS1038 into a build error instead of a silent surprise.");

static void PrintPlan(Plan plan)
{
    if (plan.Errors.Count > 0)
    {
        foreach (var error in plan.Errors)
        {
            LessonConsole.Result("error", error);
        }

        return;
    }

    LessonConsole.Result("packed", plan.Packed.Count);
    foreach (var file in plan.Packed)
    {
        LessonConsole.Bullet($"{file} -> analyzers/dotnet/cs/{file}");
    }

    LessonConsole.Result("skipped", plan.Skipped.Count);
    foreach (var (file, reason) in plan.Skipped)
    {
        LessonConsole.Bullet($"{file} ({reason})");
    }
}

static Plan BuildPlan(
    IReadOnlyList<string> files,
    IReadOnlySet<string> hostSupplied,
    IReadOnlySet<string> extraSkips,
    bool requireNoWorkspaces)
{
    var packed = new List<string>();
    var skipped = new List<(string File, string Reason)>();
    var errors = new List<string>();

    foreach (var path in files)
    {
        var normalized = path.Replace('\\', '/');
        var fileName = normalized[(normalized.LastIndexOf('/') + 1)..];
        var hasDirectory = normalized.Contains('/');
        var assemblyName = fileName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
            ? fileName[..^4]
            : fileName;

        if (!fileName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        {
            skipped.Add((fileName, "not an assembly"));
            continue;
        }

        if (hasDirectory)
        {
            skipped.Add((normalized, "satellite assembly"));
            continue;
        }

        if (requireNoWorkspaces &&
            assemblyName.Equals("Microsoft.CodeAnalysis.Workspaces", StringComparison.Ordinal))
        {
            errors.Add("RequireNoWorkspaces: a Workspaces assembly reached the copy-local set");
            continue;
        }

        if (assemblyName.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal))
        {
            skipped.Add((fileName, "host supplied"));
            continue;
        }

        if (hostSupplied.Contains(assemblyName))
        {
            skipped.Add((fileName, "host supplied"));
            continue;
        }

        if (extraSkips.Contains(assemblyName))
        {
            skipped.Add((fileName, "extra skip"));
            continue;
        }

        packed.Add(fileName);
    }

    return new Plan(packed, skipped, errors);
}

file sealed record Plan(
    List<string> Packed,
    List<(string File, string Reason)> Skipped,
    List<string> Errors);
