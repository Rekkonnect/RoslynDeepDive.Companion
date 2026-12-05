# Testing Incremental Generators

**Scenario:** a widget generator tracks its class-name step as `WidgetNames`.
The lab runs three first-edit pairs through the same driver and checks the
recorded step reasons: an edit that only changes trivia, a rename, and a newly
added class.

A generator test that only compares output cannot see incrementality. Turning on
`trackIncrementalGeneratorSteps` records what happened to each tracked output,
and `RunGeneratorsAndUpdateCompilation` keeps the driver's cache between the
first and second compilation. The expected reasons are assertions, so a cache
regression fails the lab.

**Look for:**

- the comment-only edit reports `Unchanged`;
- the rename reports `Modified`;
- the added class reports `New,Unchanged`, because the existing class is reused
  and only the new one appears;
- every scenario prints `PASS`, and the process exits with code 0.
