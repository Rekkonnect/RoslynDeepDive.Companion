# Navigating Red Nodes

**Scenario:** a refactoring assistant asks what is under the caret. The source has
a caret marker before the `total` identifier; the lab removes the marker, parses
the text, and navigates from the token to its parent chain.

**Look for:**

- the token kind, text, absolute span and parent;
- the ancestor chain from the identifier to the compilation unit;
- `FindToken` on the space before the identifier returning the previous keyword;
- `FindNode` returning the identifier node for the token's span.
