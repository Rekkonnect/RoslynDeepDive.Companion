# Symbol Signature Views

**Scenario:** an HTTP service exposes endpoint classes. The generator projects
each endpoint's public instance methods into a small route constant. The value
that travels through the pipeline is an `EndpointView` record, not the
`INamedTypeSymbol` the semantic model returned.

A symbol belongs to the compilation that produced it. Rebuilding the same source
creates a new compilation and new symbol instances. The record, built from the
endpoint name and sorted method names, compares equal across those runs, so the
tracked view step stays cached. The lab runs a second, independently built
compilation and reads the step reason to show that.

**Look for:**

- `OrdersEndpoint.Routes.g.cs` lists `Get,Post`; the private `Delete` and the
  static `Health` method are excluded;
- `UsersEndpoint.Routes.g.cs` lists `Get`;
- the second run reports `Unchanged` for `EndpointViews`, even though no symbol
  from the first compilation was reused;
- the record holds only strings, so it does not keep the old compilation alive.
