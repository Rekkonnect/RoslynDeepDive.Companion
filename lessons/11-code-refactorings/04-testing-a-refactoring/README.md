# Testing a Refactoring

**Scenario:** a library refactoring adds `ConfigureAwait(false)` to an awaited
call. The lab runs it in process, compares the whole changed text with the
expected source, and includes a negative case where the await is already
configured and the provider must offer nothing.

**Look for:**

- the positive case producing `await ReadAsync().ConfigureAwait(false)`;
- the comment and indentation surviving around the changed expression;
- the negative case asserting zero registered actions, not just equal text;
- the selection: the test marks the `await` expression's span, because a
  refactoring has no diagnostic to mark.

The comparison is exact text, so the expected source is written in the form the
refactoring produces. The positive case is not enough on its own: a refactoring
that changes unrelated code would pass it. The negative case fails when an
over-eager provider offers an action that changes the text, which is the failure
the test is there to catch.
