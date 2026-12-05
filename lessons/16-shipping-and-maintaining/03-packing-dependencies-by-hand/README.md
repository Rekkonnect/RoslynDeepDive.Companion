# Packing Dependencies by Hand

**Scenario:** a source generator, `Contoso.KeyGen`, has a transitive package
closure. The lab models the restored package graph and computes the set of
runtime assets that must be packed under `analyzers/dotnet/cs`, minus what the
compiler host already supplies.

This is the decision table from the manual route:

- Roslyn packages the generator compiles against are supplied by the compiler
  host; they are skipped.
- Some `System.*` assemblies are also host-supplied; the set changes with the
  compiler version, so record your choices.
- A package the generator loads at runtime must be packed beside it. That
  includes runtime-only packages with no compile-time assembly.
- The generator's own DLL is packed too; `IncludeBuildOutput` is false.

The lab prints one line per runtime asset. The README is the place to write down
the host-supplied set for a real project, because that list is a decision, not a
fact of the build.

**Look for:**

- `Contoso.KeyGen.Resources` marked runtime-only: it has no compile asset but is
  still in the closure;
- `System.Text.Json` and `System.Memory` packed even though they are framework
  packages, because the generator's runtime closure needs them;
- the Roslyn and `System.Collections.Immutable` packages skipped as
  host-supplied;
- the generator's own assembly listed separately from its dependencies.

A real manual project repeats this for every package: one `PackageReference`
with `PrivateAssets="all"` and `GeneratePathProperty="true"`, one `Pack` item,
and one `TargetPathWithTargetPlatformMoniker` entry. The verification is a
consumer build on a clean compiler server, not a successful package build.
