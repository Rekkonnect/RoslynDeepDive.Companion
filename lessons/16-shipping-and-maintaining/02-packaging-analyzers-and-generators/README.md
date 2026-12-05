# Packaging Analyzers and Generators

**Scenario:** a package layout reviewer reads the relative paths inside a
`.nupkg` for a SQL-guard analyzer and its release-tracking files. The lab runs
the reviewer on a broken layout and on a corrected one.

The rules encoded here:

- an analyzer or generator assembly must sit under
  `analyzers/dotnet/<language>/`, where the compiler looks for it;
- a DLL under `lib/` is an ordinary library reference, not a running analyzer;
- a DLL elsewhere is unreachable by the compiler's analyzer loader;
- the package needs `AnalyzerReleases.Shipped.md` or
  `AnalyzerReleases.Unshipped.md` under `analyzers/` when it carries analyzer
  assemblies;
- two identical entries in the archive are a packaging mistake.

The validator assumes this package ships compiler extensions, not an ordinary
runtime library. A real package can have `lib/` DLLs, but only when they are
meant to be referenced by the consumer rather than loaded as analyzers.

**Look for:**

- the broken layout's four issues: a library DLL, an unreachable tool DLL, a
  duplicate entry, and the missing release tracking after the duplicate is
  ignored;
- the corrected layout reporting `layout ok`;
- why `IncludeBuildOutput=false` and explicit `PackagePath` entries are used for
  analyzer projects: the normal build output is not the analyzer folder.
