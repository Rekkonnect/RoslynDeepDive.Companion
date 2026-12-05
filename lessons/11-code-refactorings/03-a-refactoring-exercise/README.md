# A Refactoring Exercise

**Scenario:** an outer `if` contains only another `if`, and neither has an
`else`. The two conditions can be combined with `&&`, keeping the inner body.
The refactoring is offered on the outer `if`; it registers nothing when the
pattern does not hold.

**Look for:**

- one action for `if (signedIn) { if (verified) { ... } }`;
- the merged `if (signedIn && verified)` with the inner body;
- zero actions when the inner `if` has an `else`;
- zero actions when the outer block contains another statement.

Merging nested conditions is a control-flow restructuring, not a correction:
the original code compiles and means the same thing. The provider checks the
whole pattern before offering the action: outer `else` absent, inner `else`
absent, and the outer block containing exactly the inner `if`. The condition
builder parenthesizes an operand that would otherwise change precedence.
