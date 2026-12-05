# Generating Members

**Scenario:** a telemetry scaffolder adds a private counter field and a public
`Report` method to a metrics class, so the author never writes the declaration
text by hand.

This is not an exercise solution. A `DocumentEditor` supplies a language-aware
`SyntaxGenerator`; the generator builds the field and method, and
`AddMembers` inserts both into the class.

**Look for:**

- the generated `private int _reports;` field;
- the generated `public string Report()` method returning `"healthy"`;
- `NormalizeWhitespace(eol: "\n")` giving stable line endings for the printed
  nodes;
- the final member count including the original property and both generated
  members.
