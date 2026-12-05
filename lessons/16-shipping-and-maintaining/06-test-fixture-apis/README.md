# The Test Fixture APIs

**Scenario:** a broad-catch analyzer is tested with
`CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>`. The lab builds the test state,
runs the fixture, and then shows the verifier's failure behavior directly.

The fixture is a small compiler host:

- `TestState` holds the input sources, references, additional files and
  expected diagnostics;
- `ExpectedDiagnostics` describes the diagnostic the user should see: ID,
  severity, span and message;
- `RunAsync` builds the in-memory solution, runs the analyzer, applies the
  comparisons, and throws through `DefaultVerifier` on a mismatch;
- `CreateSolutionAsync` is the virtual input hook. The lab overrides it to use
  the repository's `Net110` reference set instead of the fixture's default
  framework, which keeps the run offline and deterministic.

**Look for:**

- `status: passed` with one source and one expected diagnostic;
- the intentional `DefaultVerifier.Equal(2, 3, ...)` failure, caught so the lab
  can print it: the verifier's job is to report a primitive comparison, not to
  decide what the fixture compares;
- why the fixture is a test of the user-visible result, not of the analyzer's
  private helper methods.

The analyzer type is test input, not a package. The project suppresses the
analyzer-packaging warnings (RS1036, RS1038, RS1041, RS2008) because the lab is
an executable test host, not a shipped compiler extension. The test-only package
graph also carries an old `System.Security.Cryptography.Pkcs` with published
advisories, so the two NuGet advisory warnings are suppressed locally rather
than changing central package versions.
