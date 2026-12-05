# Analyzer Performance and Configuration

**Scenario:** a payload reader calls `int.Parse` twice and has three other
invocations. The lab runs the same rule two ways: a version that binds every
invocation, and a version that filters on the simple name `Parse` first. Then it
runs the filtered version with generated-code analysis off and on.

This is not an exercise solution. It counts bindings instead of timing anything,
so the output is deterministic and the cost model is visible.

**Look for:**

- four invocations seen in both runs, but two semantic queries in the filtered
  run and four in the naive one;
- both runs reporting the same two diagnostics;
- generated code skipped with `GeneratedCodeAnalysisFlags.None`;
- generated code analyzed and reported with `Analyze | ReportDiagnostics`;
- no clock, network or file access.

A production analyzer would also honor the cancellation token on long walks and
would use the semantic model from the context rather than creating new models.
