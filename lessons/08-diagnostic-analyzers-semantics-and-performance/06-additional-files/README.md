# Additional Files as Configuration

**Scenario:** a platform team reserves a few names for its public API. The list
lives in `forbidden-api.txt`, supplied to the analyzer as an `AdditionalText`.
The analyzer reads it once, then reports public types and ordinary public
methods whose names appear in the list.

This is not an exercise solution. The configuration is about public API names
rather than banned symbols, and the source includes an internal type and a
property that must not be reported.

**Look for:**

- the configuration file parsed with blank lines and `#` comments skipped and
  duplicate entries collapsed by the set;
- the file read once in `RegisterCompilationStartAction`, not per callback;
- `Manager` (public type) and `Util` (public method) reported;
- the internal `Util` type and the `Manager` property not reported;
- the diagnostic location being the symbol's source declaration.

The course lesson warns against reporting diagnostics on the additional file
itself. This lab follows the recommended pattern: the file supplies data, and
the diagnostics land on the C# code that consumes it.
