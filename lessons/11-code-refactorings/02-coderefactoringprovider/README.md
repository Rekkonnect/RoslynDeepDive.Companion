# CodeRefactoringProvider

**Scenario:** a `Where` lambda uses a block only to return one expression.
A refactoring provider finds the lambda under the caret and offers the
expression-bodied form. It registers nothing for a lambda whose block has more
than one statement.

**Look for:**

- one refactoring action on the single-return lambda;
- the document unchanged until the action is applied;
- the fixed member `values.Where(value => value > 0)`;
- zero actions for the two-statement block.

The provider receives a `CodeRefactoringContext` with the document and the
caret span; there is no diagnostic. `CodeAction.Create` captures the lambda and
the return expression, and the delegate runs only when the IDE previews or
applies the action. The changed document comes from
`document.WithSyntaxRoot(root.ReplaceNode(...))`.

A real extension also carries
`[ExportCodeRefactoringProvider(LanguageNames.CSharp, Name = ...)]` and
`[Shared]` so the host can discover and reuse it. This lab constructs the
provider directly.
