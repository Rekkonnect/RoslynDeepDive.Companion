# Incrementality, .Collect and Language Version

**Scenario:** a generator builds an index of class names. One provider keeps each
class as its own value; a second view calls `.Collect()` to get the whole set.
The lab runs the same driver over three compilations and reads the tracked step
reasons after each edit.

The per-class step shows fine-grained caching: existing names are `Unchanged`
and only the added class is `New`. The collected step is a single value, so the
same edit makes it `Modified` and everything downstream of it re-runs. The
generator also reads `ParseOptionsProvider` and emits a collection expression
only when the target language version supports it.

**Look for:**

- the second run reports `New,Unchanged` for `ClassName` but `Modified` for
  `AllClassNames`;
- the third run, with identical text, reports `Unchanged` for the per-class step
  and `Cached` for the collected step, because the downstream step is skipped
  entirely;
- the language version is read from the driver's parse options, and the index
  uses collection-expression syntax under C# 12 or newer;
- `.Collect()` is useful when the output needs the whole set, but it is not a
  free way to group work.
