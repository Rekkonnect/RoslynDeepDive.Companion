# The Compiler is Alive

**Scenario:** follow a small ledger project through three edits. The first snapshot
contains a call to a method that does not exist; the next edit fixes the call, and
the third adds a capability. Each edit produces a new compilation instead of
mutating the previous one.

**Look for:**

- the error count falling from one snapshot to the next;
- the `Money` syntax tree being reused by the newest compilation;
- the first snapshot still reporting its original error after later edits.

The lab uses `ReplaceSyntaxTree` to model an editor replacing one file while the
rest of the compilation stays alive.
