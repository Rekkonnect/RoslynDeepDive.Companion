# A Multi-Step Code Fix

**Scenario:** two methods return `true` from one branch of an `if`/`else` and
`false` from the other. The fix replaces the whole `if` statement with a single
`return` of the condition, negating it when the branches are reversed.

**Look for:**

- two `LAB4501` reports;
- `CanEdit` becoming `return role >= 2;`;
- `IsDenied` becoming `return !suspended;`;
- one changed document, returned from one `ReplaceNode` call.

A multi-step fix still produces one changed `Document`; the IDE applies it as one
edit. This fix rewrites the branch structure and both branch returns together,
and keeps the original statement's leading and trailing trivia so the surrounding
indentation survives. The negated case also unwraps an existing `!` instead of
producing `!!condition`.
