# Symbols and Their Kinds

**Scenario:** a documentation helper builds an index of everything a billing file
declares, so a reviewer can see the symbol kind behind each declaration node.

This is not an exercise solution. It uses the same `GetDeclaredSymbol` call on
different syntax nodes and lets the resulting symbol report its own kind.

**Look for:**

- the `NamedType`, `Field`, `Property`, `Method`, `Parameter` and `Local` rows;
- the constructor and the method both arriving as `Method` symbols;
- the source-order list and the count-by-kind summary;
- the implicit auto-property backing fields staying out of the index.
