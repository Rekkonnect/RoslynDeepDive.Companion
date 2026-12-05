# Testing an Analyzer

**Scenario:** a small in-process harness tests an empty-catch analyzer with
three cases: an empty catch, a handled catch, and a comment-only catch that is
still empty of statements. Each case marks its expected span with `[|` and `|]`,
the same convention the Roslyn testing packages use.

This is not an exercise solution. It uses a miniature markup parser and plain
assertions instead of `Microsoft.CodeAnalysis.Testing`, so the mechanics of the
test are visible.

**Look for:**

- the markup removed before compilation and turned into an expected span;
- the check of diagnostic id, severity, count and exact span;
- a positive case, a negative case and a boundary case;
- the comment-only catch being reported because trivia is not a statement;
- the exit code being non-zero if any case fails.

In a real test project, `CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>` reads
the same markup, compiles the source with reference assemblies and compares the
diagnostics for you.
