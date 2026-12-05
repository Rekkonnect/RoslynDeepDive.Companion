# C# 15 in the Compiler API

**Scenario:** a payment service declares a union result, a closed ledger
hierarchy and a collection expression with a capacity argument. The lab reads
each feature through the layer where C# 15 exposes it: syntax, symbol,
conversion and operation.

Each construct answers a different tooling question. A union is a struct symbol
with `IsUnion` and `UnionCaseTypes`, and converting a case value reports
`Conversion.IsUnion`. `closed` is a contextual modifier on the declaration, and
`IsClosed` is the symbol's answer. `with(...)` is a collection element in syntax
and constructor arguments in the operation tree.

**Look for:**

- the union's syntax cases and symbol cases agree, and the symbol is a `Struct`
  with `IsUnion = true`;
- the `new Approved("A-1")` conversion reports `IsUnion = true` at its source
  location;
- the closed type reports `IsClosed = true`, `IsAbstract = true`, and its
  direct descendants are `CreditEntry` and `DebitEntry`;
- the collection target is `List<string>`, the construct method is `List(int)`,
  there is one construct argument and two elements.
