# Locations and Analyzer Actions

**Scenario:** a payment client catches an `HttpRequestException` and rethrows the
caught object, which resets the stack trace. A second method uses `throw;`
correctly. The analyzer registers one syntax-node action and reports at the
`throw` keyword.

This is not an exercise solution. The rule is about rethrowing a caught object
rather than an async method without `await`, and the source is a payment client.

**Look for:**

- `RegisterSyntaxNodeAction` running once per throw statement;
- `GetDeclaredSymbol` on the catch declaration and `GetSymbolInfo` on the
  expression deciding whether the two symbols are the same;
- the diagnostic span versus the whole statement span;
- the clean `throw;` and the clean `throw new` (not present here) staying silent.

The location is part of the rule: the `throw` keyword is the smallest span that
explains the mistake, while the whole statement also squiggles the expression.
