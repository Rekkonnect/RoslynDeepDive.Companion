# From Diagnostic to Code Fix

**Scenario:** an analyzer reports a fully qualified framework type such as
`System.String` and suggests the C# keyword. A code fix provider turns each
diagnostic into a `CodeAction` that replaces the qualified name with `string`
or `int` while keeping the surrounding trivia.

**Look for:**

- two `LAB4001` reports, one on `System.String` and one on `System.Int32`;
- the document text being unchanged while the action is only registered;
- the changed declarations after `CodeActionRunner` applies the action;
- the `CodeAction` delegate receiving a `Document` and returning a changed
  `Document` — the fix never edits text directly.

The fix is tied to the diagnostic: `FixableDiagnosticIds` names `LAB4001`, and
`RegisterCodeFixesAsync` finds the node from the diagnostic's location. A
production fix would add tests for aliases and for qualified names that do not
resolve to a framework type. A real extension also carries
`[ExportCodeFixProvider(LanguageNames.CSharp, Name = ...)]` and `[Shared]`; this
lab constructs the provider directly.
