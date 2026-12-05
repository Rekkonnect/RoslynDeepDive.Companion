# Symbol Actions and Operation Analysis

**Scenario:** a cleanup worker has a mutable static field and calls
`GC.Collect()` with no arguments. The lab uses one symbol action for the field
rule and one operation action for the call rule.

This is not an exercise solution. The rules are about static mutable state and
forced collections rather than field naming and `TODO` log messages.

**Look for:**

- `RegisterSymbolAction(SymbolKind.Field)` receiving the field symbol directly;
- `RegisterOperationAction(OperationKind.Invocation)` receiving the bound call;
- `_runs` reported at its declaration, not at its use;
- `GC.Collect()` reported at the method name, while `GC.Collect(2)` and
  `GC.WaitForPendingFinalizers()` stay clean;
- the operation rule reading `TargetMethod` and `Arguments` instead of resolving
  an expression by hand.
