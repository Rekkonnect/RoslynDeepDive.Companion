# Editing a Syntax Root

**Scenario:** a scaffold tool turns a stub `Worker` class into a runnable one:
remove a legacy field, replace an empty method body, and insert a `Stop` method
after the last surviving method.

This is not an exercise solution. One `SyntaxEditor` records all three operations
against the original root and applies them together with `GetChangedRoot()`.

**Look for:**

- the method list becoming `Run, RetryCount, Stop`;
- the `_started` field and `TODO` marker being gone;
- the replaced `Run` body printing `worker running`;
- the `RetryCount` anchor surviving the remove and replace operations.
