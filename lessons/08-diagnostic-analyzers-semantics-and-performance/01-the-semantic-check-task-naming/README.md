# The Semantic Check: Awaitable Naming

**Scenario:** a job runner returns `Task`, `ValueTask<T>`, a custom awaitable
with an instance `GetAwaiter`, a custom awaitable with an extension
`GetAwaiter`, and a type from another namespace that happens to be named
`Task`. The lab checks the awaitable pattern on each bound return type and flags
the methods whose names do not end in `Async`.

This is not an exercise solution. The types, names and table are different from
the course exercise, and the vendor `Task` shows why the type name is not
evidence.

**Look for:**

- `Task`, `ValueTask<T>` and both custom awaitables satisfying the pattern;
- the awaiter needing `IsCompleted`, `GetResult` and `INotifyCompletion`;
- `Vendor.Task` failing the pattern even though its name would fool a string
  check;
- the misnamed methods collected in source order.

The compiler knows the awaitable pattern but does not expose an `IsAwaitable`
API, so the lab builds the pattern from symbols and conversions.
