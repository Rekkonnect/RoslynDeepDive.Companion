# Classification and Navigation

**Scenario:** a partial `RouteTable` is declared twice and used by a small
router. The lab puts a caret on the class name, on a call to `Add`, and on
`Console`, then combines the classification and navigation answers for each
caret.

This is optional practice for the course quiz. It uses a different partial type
and a different set of caret positions. The course lesson is a quiz because
`SymbolFinder` reference search needs a desktop or server host; a browser-hosted
runner cannot initialize Roslyn's persistent storage.

**Look for:**

- `RouteTable` has two declarations and one reference; the definitions are
  printed in source order;
- `Add` has one declaration and one reference at the call site;
- `Console` is a metadata symbol with no source declaration, so its definition
  is `metadata`;
- the classification is the category of the span at the caret, not a color;
- a symbol with no source declaration still has references.
