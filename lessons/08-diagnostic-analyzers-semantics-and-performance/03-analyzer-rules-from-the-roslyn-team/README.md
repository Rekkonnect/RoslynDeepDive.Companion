# Analyzer Rules from the Roslyn Team

**Scenario:** three small demonstrations of the Roslyn team's analyzer guidance:
report at the smallest useful span, treat compilations and symbols as immutable
snapshots, and filter cheap syntax before binding.

This is not an exercise solution and it does not restate the quiz. Each
principle is shown with a runnable analyzer or compilation.

**Look for:**

- the `else` keyword span versus the whole `if` statement span;
- the first compilation still describing `Compute` after the second compilation
  replaces the tree with `Calculate`;
- the old method symbol keeping its declaration syntax reference;
- five invocations seen but only three semantic queries, because the simple name
  `Write` filters out `Save` before `GetSymbolInfo` is called;
- no timing measurements: the point is the number of bindings, not a benchmark.
