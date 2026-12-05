# Navigation and Quick Info

**Scenario:** a monitoring application has one `IProbe` interface and two
implementations. The lab puts a caret on the interface declaration, on a call
to `Read`, and on `Console`, then asks the same navigation services the editor
uses.

This is optional practice for the course quiz. The source, the caret positions
and the output are independent of the quiz. The course lesson is a quiz because
`SymbolFinder` reference search needs a desktop or server host; a browser-hosted
runner cannot initialize Roslyn's persistent storage.

**Look for:**

- `IProbe` has a source definition and two implementations;
- `Read` at the call site binds to the interface member, not to either
  implementation, and its definition points back at the interface;
- `Console` is a metadata symbol: it has no source declaration, so definition
  reports `metadata`;
- the reference count excludes the declaration;
- quick info is the symbol's display string (plus documentation in a real IDE).
