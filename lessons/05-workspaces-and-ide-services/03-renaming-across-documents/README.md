# The Solution Editor

**Scenario:** two reports repeat `subtotal * 0.2m`. One `SolutionEditor` adds a
`CalculateTax` method to `Shared` and replaces both occurrences across the
documents.

This is optional practice for the course exercise. The lab uses the same
cross-document abstraction pattern with a different set of files and a different
expression.

**Look for:**

- the new `Shared.CalculateTax(decimal subtotal)` method in `Shared.cs`;
- both `Orders.cs` and `Reports.cs` reporting `changed`;
- two replacements recorded by the same editor;
- the original solution remaining untouched until `TryApplyChanges`;
- `GetChangedSolution()` returning the combined result of every edit.
