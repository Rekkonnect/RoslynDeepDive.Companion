# Code Actions and Document Edits

**Scenario:** a style analyzer reports an explicit array creation with an
initializer in a field. The code fix replaces that one expression with a C#
collection expression, leaving the field, its comment and the rest of the
document alone.

**Look for:**

- the `LAB4101` diagnostic on `new string[] { ... }`;
- the document staying unchanged while the `CodeAction` is registered;
- the changed field `["Mon", "Tue", "Wed"]`;
- the comment above the field surviving, because the new node takes the old
  node's leading and trailing trivia.

A code action describes an edit; it does not perform one. `ApplyChangesOperation`
carries the changed solution, and the IDE is what commits it. This lab hands the
same changed document to `CodeActionRunner`, which follows the apply path a host
uses.
