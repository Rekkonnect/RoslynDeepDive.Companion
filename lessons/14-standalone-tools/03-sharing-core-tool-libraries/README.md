# Sharing Core Tool Libraries

**Scenario:** two standalone tools, a migration CLI and an editor preview, both
call the same versioned rewrite library. A third tool carries a copied helper
that has already drifted. The lab runs all three over the same options file.

The shared library gives both consumers one implementation, one version and one
place to fix a bug. The copied helper keeps a different target name and a
different release schedule, so the same input produces a different result.

**Look for:**

- the CLI and the preview report the same library version and the same output;
- the copied helper reports an older version and a stale key name;
- why a shared helper belongs in a library, while code that must differ for each
  consumer is the case for source generation;
- the library's public surface: parse, rewrite, return text. Everything else is
  an implementation detail.

This is a code-level model of the packaging decision, not a package build. The
same choice appears in a real repository as a project or package reference
instead of a copied source file.
