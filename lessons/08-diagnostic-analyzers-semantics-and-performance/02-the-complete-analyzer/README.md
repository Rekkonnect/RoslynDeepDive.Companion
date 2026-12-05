# The Complete Analyzer

**Scenario:** a feed pump has an async void start method, a `Task`-returning
method without the `Async` suffix, and several methods that are fine. One
callback resolves the method symbol once and feeds two rule methods.

This is not an exercise solution. The source is an ingestion pump, and the output
also shows the two rules staying independent: an async void method returns
`void`, so it cannot also trigger the awaitable-naming rule.

**Look for:**

- `SupportedDiagnostics` returning both descriptors;
- `AnalyzeMethod` resolving the symbol once and dispatching to two small rules;
- `Start` reporting `RDD0801`;
- `Warm` reporting only the naming rule because it is not async;
- `DrainAsync`, `FlushAsync` and `Stop` staying clean.

The awaitable pattern is the same one the previous lesson builds: instance or
extension `GetAwaiter`, then `IsCompleted`, `GetResult` and
`INotifyCompletion` on the awaiter.
