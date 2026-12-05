# Diagnostics, Descriptors and Initialization

**Scenario:** an account posts while holding `lock (this)`, a lock target that
callers can also acquire. The lab defines one rule for that mistake, prints its
descriptor, and runs the same analyzer twice: once skipping generated code and
once analyzing it.

This is not an exercise solution. The rule and source are different from the
course's `async void` rule, and the second run demonstrates the generated-code
knob rather than only the default.

**Look for:**

- the descriptor's id, title, message format, category and severity;
- `ConfigureGeneratedCodeAnalysis(None)` skipping the generated file;
- `Analyze | ReportDiagnostics` including it;
- `EnableConcurrentExecution` and `RegisterSyntaxNodeAction` in `Initialize`;
- the same callback producing a different count only because the configuration
  changed.

A production analyzer usually has a parameterless constructor so the compiler
can discover it. This lab passes the configuration flag explicitly because it
is running the analyzer in process.
