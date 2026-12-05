# Syntax and Semantics

**Scenario:** compare `var value = Celsius;` with `int value = Celsius;` in the
same small class. The text differs; the meaning does not.

This lab is about the boundary, not about a style rule. The syntax tree sees
different types (`VarKeyword` versus `PredefinedType`), while the semantic model
resolves both references to `int`.

**Look for:**

- `trees equivalent: False` — syntax compares shapes, not meaning;
- the two declaration kinds;
- the same resolved type from `GetTypeInfo` on both references.
