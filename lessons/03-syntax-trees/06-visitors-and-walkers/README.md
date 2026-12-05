# Visitors and Walkers

**Scenario:** find every invocation in a small notifier, three ways: a manual
`DescendantNodes` query, a walker, and a visitor. One invocation sits inside a
lambda, so a walker that stops at lambda bodies sees fewer calls.

**Look for:**

- the query and full walk finding all four invocations;
- the walker that skips lambda bodies finding three;
- the visitor finding nothing when only the root is visited, then finding all
  four when the caller supplies the traversal.

The shapes differ in who owns traversal, not in which node types they can dispatch.
