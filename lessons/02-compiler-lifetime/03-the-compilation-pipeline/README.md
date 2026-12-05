# The Compilation Pipeline

**Scenario:** walk a pricing snippet through the public stages of a build: parse,
declare, bind, generate (by adding a second tree), lower, and emit. The generated
tree adds a synchronous method and an async method to the same partial class.

**Look for:**

- the syntax tree and its token count from parsing;
- the declared type and members from the semantic model;
- `TaxRate` binding to a field;
- the tree count and method count growing after generation;
- the emitted assembly size and the async state machine type in metadata.

Lowering has no public API; its output is visible only in the emitted metadata and
IL, which is why the final step reads the assembly back.
