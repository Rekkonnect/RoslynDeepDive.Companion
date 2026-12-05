# Symbols Across the Language Boundary

**Scenario:** a `Pricing.Contracts` assembly is compiled and emitted to an image.
A `Storefront` project references that image, and also declares its own
`Storefront.Order` type. The lab looks up `Pricing.Contracts.Order` in both
compilations and compares the symbols.

Two compilations never share symbol objects, even when one reads the other's
metadata. `SymbolEqualityComparer.Default.Equals` returns `false` for the same
type seen from two sides. A stable key has to be assembled from data both views
can produce:

- the containing assembly's identity name, which separates two assemblies that
  declare a type with the same name;
- the fully qualified type name, which does not depend on how the source was
  written.

**Look for:**

- the library and consumer keys are equal;
- `reference equal: False`, even though the keys match;
- `Storefront.Order` has a different key because its assembly and full name
  differ;
- why a rename or refactoring tool must not compare symbols with `==` across
  compilations.

The consumer is an in-memory workspace document; the library is a real emitted
image. The metadata reference creates the same separation a package or a
different language's compiled output would create.
