# Async Void: Your First Syntax Rule

**Scenario:** a media transcoder has one async void method, one async void
local function, and two methods that are fine. The lab implements the first
syntax rule as a real analyzer and runs it in process.

This is not an exercise solution. The source is a transcoder rather than a
generic sample, and the rule also covers local functions, which the course
starter does not.

**Look for:**

- the predicate uses only modifiers and the return type: no semantic model;
- both a method declaration and a local function are registered;
- `PublishAsync` (async `Task`) and `Cancel` (not async) are not flagged;
- the diagnostic is reported on the identifier, so the squiggle is the name;
- the analyzer only produces output when `WithAnalyzers` drives it.
