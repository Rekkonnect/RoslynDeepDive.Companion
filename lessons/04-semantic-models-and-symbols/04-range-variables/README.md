# Range Variables

**Scenario:** a report helper explains each variable introduced by a LINQ query
and asks the semantic model what type it has at every place it is used.

This is not an exercise solution. It contrasts a query range variable with an
ordinary local: the local exposes a `Type`, while the range variable only gains a
type at its use site.

**Look for:**

- `item` and `inStock` declared by query clauses with kind `RangeVariable`;
- the `StockItem` and `bool` types read from `GetTypeInfo` at each use;
- the local `report` exposing its type directly from `ILocalSymbol`;
- the note explaining why `IRangeVariableSymbol` has no type of its own.
