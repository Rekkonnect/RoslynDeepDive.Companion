# Suppression vs Configuration

**Scenario:** a concurrency analyzer flags every blocking wait on a task. A report
queue blocks on purpose while it drains during shutdown. The lab compares two
ways to make that report go away: a suppressor that removes one occurrence and
records a justification, and compilation configuration that turns the rule off
for the whole compilation.

**Look for:**

- two `LAB1001` reports without the suppressor;
- one suppressed report and one remaining report when the suppressor runs;
- the `SP1001` justification attached to the suppressed occurrence;
- zero reports when `LAB1001` is configured as `Suppress`, with no
  per-occurrence record at all.

Configuration is a severity decision for a scope. A suppressor is a rule about
one occurrence: it can only remove a diagnostic another analyzer already
reported, and it cannot change severity or report a diagnostic of its own.
