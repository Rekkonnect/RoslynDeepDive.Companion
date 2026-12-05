# The Analyzer Model

**Scenario:** a slot picker switches on an hour without a `default` arm. The lab
builds the smallest possible analyzer for that rule and then shows the three
pieces the driver needs: the descriptor, the registrations in `Initialize`, and
`CompilationWithAnalyzers`.

This is not an exercise solution. The rule is different from the course's
`async void` example, and the output exposes the descriptor's public contract
rather than a single diagnostic string.

**Look for:**

- the descriptor fields (id, title, message format, category, severity);
- the analyzer attribute and the language it declares for discovery;
- `SupportedDiagnostics` as the list of rules the analyzer promises;
- the analyzer object doing nothing before a driver runs it;
- the diagnostic appearing only after `WithAnalyzers` executes the callback.
