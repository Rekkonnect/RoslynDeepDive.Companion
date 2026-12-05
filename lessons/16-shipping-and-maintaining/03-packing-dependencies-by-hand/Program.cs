using System;
using System.Collections.Generic;
using System.Linq;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Packing dependencies by hand: computing the closure");

var packages = new Dictionary<string, Package>(StringComparer.Ordinal)
{
    ["Contoso.KeyGen"] = new(
        Dependencies:
        [
            "Humanizer.Core",
            "SmartFormat",
            "Contoso.KeyGen.Resources",
            "Microsoft.CodeAnalysis.CSharp",
            "Microsoft.CodeAnalysis.Common",
        ],
        RuntimeAssets: ["Contoso.KeyGen.dll"]),
    ["Contoso.KeyGen.Resources"] = new(
        Dependencies: [],
        RuntimeAssets: ["Contoso.KeyGen.Resources.dll"],
        CompileAssets: []),
    ["Humanizer.Core"] = new(
        Dependencies: ["System.Text.Json"],
        RuntimeAssets: ["Humanizer.dll"]),
    ["SmartFormat"] = new(
        Dependencies: ["System.Text.Json", "System.Collections.Immutable"],
        RuntimeAssets: ["SmartFormat.dll"]),
    ["System.Text.Json"] = new(
        Dependencies: ["System.Memory", "System.Runtime.CompilerServices.Unsafe"],
        RuntimeAssets: ["System.Text.Json.dll"]),
    ["System.Memory"] = new(
        Dependencies: ["System.Runtime.CompilerServices.Unsafe"],
        RuntimeAssets: ["System.Memory.dll"]),
    ["System.Collections.Immutable"] = new(
        Dependencies: [],
        RuntimeAssets: ["System.Collections.Immutable.dll"]),
    ["System.Runtime.CompilerServices.Unsafe"] = new(
        Dependencies: [],
        RuntimeAssets: ["System.Runtime.CompilerServices.Unsafe.dll"]),
    ["Microsoft.CodeAnalysis.CSharp"] = new(
        Dependencies: ["Microsoft.CodeAnalysis.Common"],
        RuntimeAssets: ["Microsoft.CodeAnalysis.CSharp.dll"]),
    ["Microsoft.CodeAnalysis.Common"] = new(
        Dependencies: [],
        RuntimeAssets: ["Microsoft.CodeAnalysis.dll"]),
};

var hostProvided = new HashSet<string>(StringComparer.Ordinal)
{
    "Microsoft.CodeAnalysis.CSharp",
    "Microsoft.CodeAnalysis.Common",
    "System.Collections.Immutable",
    "System.Runtime.CompilerServices.Unsafe",
};

var plan = BuildPackClosure("Contoso.KeyGen", packages, hostProvided);

LessonConsole.Result(
    "closure",
    $"{plan.Packed.Count} packed, {plan.Skipped.Count} host-provided");

LessonConsole.Section("Pack these under analyzers/dotnet/cs");
foreach (var name in plan.Packed)
{
    var package = packages[name];
    var marker = package.IsRuntimeOnly ? " (runtime-only)" : string.Empty;
    LessonConsole.Bullet($"{name}{marker} -> {string.Join(", ", package.RuntimeAssets)}");
}

LessonConsole.Section("Skip these: the compiler host supplies them");
foreach (var name in plan.Skipped)
{
    LessonConsole.Bullet(name);
}

LessonConsole.Section("Also pack the generator itself");
LessonConsole.Bullet("Contoso.KeyGen.dll -> analyzers/dotnet/cs/Contoso.KeyGen.dll");

LessonConsole.Note("The closure is built from runtime assets; a compile-only list misses runtime-only packages.");
LessonConsole.Note("Every packed package needs PrivateAssets=all and GeneratePathProperty=true.");
LessonConsole.Note("Verify on a clean compiler server: dotnet build-server shutdown, then build a consumer.");

static PackPlan BuildPackClosure(
    string root,
    IReadOnlyDictionary<string, Package> packages,
    IReadOnlySet<string> hostProvided)
{
    var visited = new HashSet<string>(StringComparer.Ordinal) { root };
    var packed = new SortedSet<string>(StringComparer.Ordinal);
    var skipped = new SortedSet<string>(StringComparer.Ordinal);
    var pending = new Stack<string>();
    pending.Push(root);

    while (pending.Count > 0)
    {
        var current = pending.Pop();
        if (!packages.TryGetValue(current, out var package))
        {
            continue;
        }

        foreach (var dependency in package.Dependencies)
        {
            if (!visited.Add(dependency))
            {
                continue;
            }

            if (hostProvided.Contains(dependency))
            {
                skipped.Add(dependency);
                continue;
            }

            packed.Add(dependency);
            pending.Push(dependency);
        }
    }

    return new PackPlan(packed, skipped);
}

file sealed record Package(
    string[] Dependencies,
    string[] RuntimeAssets,
    string[]? CompileAssets = null)
{
    public bool IsRuntimeOnly =>
        CompileAssets is { Length: 0 } && RuntimeAssets.Length > 0;
}

file sealed record PackPlan(
    SortedSet<string> Packed,
    SortedSet<string> Skipped);
