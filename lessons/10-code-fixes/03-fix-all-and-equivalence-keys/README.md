# Fix All and Equivalence Keys

**Scenario:** a style analyzer reports every `var` local that has an initializer.
The code fix replaces `var` with the type the semantic model infers. The lab runs
the fix through `BatchFixer` for all diagnostics in the document, then asks for a
fix-all with a different equivalence key.

**Look for:**

- three `LAB4201` reports and one code action shape;
- all three declarations becoming explicit after fix-all;
- the second fix-all returning no action because `use-explicit-type` does not
  match `UseExplicitType`.

The equivalence key is the contract between a code fix and its fix-all
provider: only the action whose key matches the `FixAllContext` is applied.
`BatchFixer` is the supplied provider for independent local edits. It computes
each fix from the same starting solution and merges the text changes, so it is
the wrong choice for overlapping or nested edits.
