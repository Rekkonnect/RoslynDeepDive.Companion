# Testing a Code Fix

**Scenario:** a small analyzer reports comparisons between a boolean and a
literal (`flag == true`, `flag == false`). The code fix simplifies them. The lab
runs the analyzer and the fix in process and compares the changed text with an
expected source, exactly as a code-fix test does.

**Look for:**

- two positive cases, one for `== true` and one for `== false`;
- two negative cases: different operands, and a condition that is already simple;
- each positive case asserting that an action was registered and that the
  resulting text matches the expected source;
- each negative case asserting that no action was registered.

The comparison is exact text. The expected source is written in the form the fix
produces, including spacing, because a difference in spacing is a difference in
the text. The positive `== true` case keeps the comment above the `if`, which
shows that the replacement keeps the original node's trivia. A fix-all provider
would need its own case with several occurrences; that behavior is a separate
check from the single-occurrence fix.
