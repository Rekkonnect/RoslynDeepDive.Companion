# Generated Code Rebinds the Program

**Scenario:** a checkout method calls a `Metrics` type that does not exist yet.
A generator checks the incoming compilation, sees the missing type, and adds it.
The lab shows the same program before and after that addition.

This is the two-analysis lesson in runnable form. The first compilation contains
only the hand-written tree, so the call is an error. The driver merges generated
source into a new compilation; the call now binds to a real method. The original
compilation is unchanged.

**Look for:**

- the first analysis reports an error for `Metrics`;
- one generated file, `Metrics.g.cs`;
- the second analysis reports zero errors and the call binds to
  `Metrics.Counter(string)`;
- the original compilation still reports its error, because it is an immutable
  snapshot of the hand-written code.
