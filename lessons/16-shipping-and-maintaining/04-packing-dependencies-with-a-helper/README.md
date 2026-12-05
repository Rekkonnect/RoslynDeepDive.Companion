# Packing Dependencies With a Helper

**Scenario:** a reusable MSBuild helper filters the generator project's
copy-local set and packs the surviving assemblies under `analyzers/dotnet/cs`.
This lab models the helper's selection rules in a plain console program, so the
decisions are visible without running MSBuild.

The real helper hooks into `GetTargetPathDependsOn`, reads the runtime files
after `ResolveReferences`, and skips:

- files that are not `.dll`;
- satellite assemblies in culture folders such as `fr/`;
- Roslyn and other host-supplied assemblies;
- names in the project's extra-skip list.

It also packs the same files as target paths for consumers that use a
`ProjectReference`, and it can fail the build when a Workspaces assembly reaches
the closure. That last check is the RS1038 warning turned into an error: the
command-line compiler does not provide the Workspaces assemblies.

**Look for:**

- the full set fails on `Microsoft.CodeAnalysis.Workspaces.dll`;
- the clean set packs the generator, `SmartFormat`, `System.Text.Json`, and
  `System.Memory`;
- `Humanizer` is skipped by `GeneratorExtraSkipAssemblies`, which is safe only
  because the generator never loads it;
- the satellite resource assemblies and the non-DLL files are skipped;
- why the helper reads the runtime set: a compile-only list misses a
  runtime-only package.
