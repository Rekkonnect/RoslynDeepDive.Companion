# Syntax Visitors

**Scenario:** build a canonical fingerprint for expressions, the way a duplicate
detection tool might compare two code fragments. A generic syntax visitor gives
each node type its own method and composes the result from the children.

**Look for:**

- the prefix form produced for binary, unary, parenthesized, member-access and
  invocation expressions;
- parentheses changing the fingerprint even when the inner expression is the same;
- `unsupported` for an object creation the visitor does not handle;
- `invalid` for an expression that does not parse.
