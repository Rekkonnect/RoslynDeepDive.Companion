# Method-Like Symbols

**Scenario:** a geometry library is documenting every callable it exposes. The
helper prints the `MethodKind`, metadata name and extension status for a
constructor, an accessor, an operator, a conversion, a local function and an
extension method.

This is not an exercise solution. It shows that `SymbolKind.Method` covers many
different callables, and that the same extension method looks different at its
declaration and at a reduced call site.

**Look for:**

- `Constructor`, `PropertyGet`, `UserDefinedOperator`, `Conversion` and
  `LocalFunction` arriving as method symbols;
- the CLR metadata names such as `.ctor`, `get_Value`, `op_Addition` and
  `op_Implicit`;
- `Add` as `Ordinary` with `IsExtensionMethod=True` at the declaration;
- `Add` as `ReducedExtension` at the call, with `ReducedFrom` pointing back to the
  declaration.
