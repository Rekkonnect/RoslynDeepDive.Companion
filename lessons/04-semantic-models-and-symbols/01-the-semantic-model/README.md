# The Semantic Model

**Scenario:** a review helper prints what the compiler inferred for each `var` in a
checkout calculation, then asks the model what a property, a constant and a binary
expression mean.

This is not an exercise solution. It explores the per-tree semantic model: the
syntax tree still contains `var`, and the model supplies the bound type, the
declared symbol and the folded constant.

**Look for:**

- the declared local symbols and their `decimal` types;
- the property symbol that `Subtotal` binds to;
- the constant value behind `TaxRate`;
- the type of `Subtotal * TaxRate` without evaluating anything at run time.
