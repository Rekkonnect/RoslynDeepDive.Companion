# Operation Visitors: Reading One Bound Node

**Scenario:** a rule-engine debugger classifies the expression that powers each
rule, so an author can see the bound kind instead of the text.

This is not an exercise solution. One `OperationVisitor` handles literals,
invocations, object creations, binary operators and conversions, then stops. It
does not descend into nested operations.

**Look for:**

- `42` as a literal with its type and constant value;
- `1 + 2 * 3` reporting only the root `Add` operation;
- the cast becoming a conversion and the constructor call naming its type;
- `System.Math.Max(1, 2)` reporting the resolved target method;
- `nameof` falling through to `DefaultVisit` as `other:NameOf`.
