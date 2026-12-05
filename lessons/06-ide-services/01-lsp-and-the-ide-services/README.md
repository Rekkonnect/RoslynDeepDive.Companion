# LSP and the IDE Services

**Scenario:** a dispatcher service models the requests a language server receives
for a small fleet of vehicles. It answers definition, references,
implementations, hover and semantic-token requests from one in-memory workspace.

This is not an exercise solution and it does not implement the JSON-RPC wire
format. It shows the layer LSP transports: Roslyn's workspace, symbols and
classification services. The protocol is a transport; the answers come from the
services below it.

**Look for:**

- the advertised capabilities and the service that calculates each answer;
- `SymbolFinder` binding one caret position to a symbol before definition,
  reference and implementation queries;
- classification returning a category such as `class name`, not a color;
- the contrast between a source declaration and a metadata-only symbol.
