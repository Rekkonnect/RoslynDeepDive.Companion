# C# 15 Through Roslyn

**Scenario:** one source file declares a union, a closed hierarchy and a
collection expression with constructor arguments. The lab parses it under C# 14
and C# 15, then reads each construct through the layer where it appears.

The point is the version gate. `union` and `closed` are ordinary identifiers
under C# 14, so the file does not parse there. Under C# 15 the same text becomes
new syntax nodes, symbols and operations. The union also needs the .NET 11
runtime types, which is why the lab compiles against the Net110 reference set.

**Look for:**

- C# 14 reports parse errors; C# 15 reports none;
- the union symbol is a `Struct` with `IsUnion = true`, and its case types are
  `Circle` and `Square`;
- the object creation converting to `Shape` reports `Conversion.IsUnion`;
- the closed type reports `IsClosed = true` and has two source descendants;
- the collection expression has a `with` element, one construct argument and
  two elements.
