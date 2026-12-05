# From Source Text to a Syntax Tree

**Scenario:** parse a small build-plan file and inspect the tree the parser built.
Then parse an incomplete fragment, the kind an editor sees while the user is still
typing, and confirm that a usable tree still comes back.

**Look for:**

- the root kind, source length and round-trip text;
- counts of usings, nested classes, methods and properties;
- the top-level member the namespace produced;
- the incomplete fragment's parse diagnostics alongside its method node.
