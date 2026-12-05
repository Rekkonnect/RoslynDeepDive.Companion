# Parse and Rewrite Source Text

**Scenario:** a standalone migration tool renames a configuration property,
`TimeoutMs`, to `TimeoutMilliseconds` in a small options class. The tool parses
the file, rewrites the declaration and every use, and prints the resulting tree
as text.

This is a syntax-only rewrite. It matches an identifier by its text, so it cannot
tell a property reference from an unrelated identifier with the same spelling. A
production rename would use the semantic model or a rename service.

**Look for:**

- the property declaration is changed through its identifier token, not through
  an `IdentifierNameSyntax`;
- every reference in the class is an `IdentifierNameSyntax` and is changed too;
- the original syntax tree is not mutated; the rewriter builds a new tree;
- `NormalizeWhitespace(eol: "\n")` gives the report a stable shape.
