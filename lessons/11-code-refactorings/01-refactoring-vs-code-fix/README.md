# Refactoring vs Code Fix

**Scenario:** two snippets make the trigger difference concrete. Snippet A reads
`DateTime.Now`, so an analyzer reports a diagnostic and a code fix offers
`DateTime.UtcNow`. Snippet B is valid code that allocates an empty `List<string>`;
no analyzer reports anything, but a refactoring offers a collection expression.

**Look for:**

- one `LAB5001` report on snippet A and zero on snippet B;
- one code fix on A with a diagnostic, and one refactoring on B without one;
- the refactoring offering nothing when the caret is on snippet A's clock read;
- the same end product from both: a `CodeAction` that returns a changed
  `Document`.

The entry points differ because the questions differ. A `CodeFixProvider`
receives a `CodeFixContext` carrying diagnostics. A `CodeRefactoringProvider`
receives a `CodeRefactoringContext` carrying a document and the caret span. Both
are voluntary until the user applies the action; the changed solution is what
the IDE commits.
