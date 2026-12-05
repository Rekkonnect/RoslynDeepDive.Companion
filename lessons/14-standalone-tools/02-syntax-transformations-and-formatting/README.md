# Syntax Transformations and Formatting

**Scenario:** a method rename in a small invoice calculator, run twice. One
rewrite carries the original token's trivia; the other builds a fresh identifier
and drops it. The lab prints both results so the difference is visible.

`ToFullString()` writes every token, including leading and trailing trivia.
Replacing a token with `SyntaxFactory.Identifier(newName)` therefore removes the
comments and spacing that belonged to the old token. A real tool carries
`LeadingTrivia` and `TrailingTrivia` forward, as the first rewrite does.

**Look for:**

- the leading `/* tax step */` and trailing `/* done */` comments around the
  renamed call in the first output;
- their absence in the second output;
- the indentation that survives only in the trivia-preserving version;
- why the lab does not use `Environment.NewLine`: `ToFullString()` keeps the
  endings already in the tree, and generated text should choose `\n` explicitly.
