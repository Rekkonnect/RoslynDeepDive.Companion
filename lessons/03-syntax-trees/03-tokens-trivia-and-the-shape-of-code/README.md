# Tokens, Trivia and the Shape of Code

**Scenario:** inspect a feature-flagged configuration class that contains line
comments, a documentation comment, block comments and a `#if`/`#else`/`#endif`
directive. The code's meaning is small; most of the file is trivia.

**Look for:**

- comment and directive counts from the outer trivia;
- the larger count when trivia is descended into structured trivia;
- the doc comment and preprocessor directives that expose a structure;
- the token that owns the block comment, and the token whose previous neighbor is
  the identifier you asked for.
