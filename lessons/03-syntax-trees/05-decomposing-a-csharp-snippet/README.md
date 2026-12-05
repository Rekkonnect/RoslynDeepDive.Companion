# Decomposing a C# Snippet

**Scenario:** turn a small orders file into a review digest. The lab prints counts
for the whole tree and then a compact, indented outline of the declarations and
control-flow statements, with each node's source position.

**Look for:**

- usings, namespace, type and method counts;
- token and trivia counts;
- the outline's indentation showing red ancestry, not just printed entries;
- the difference between a declaration outline and every node in the tree.
