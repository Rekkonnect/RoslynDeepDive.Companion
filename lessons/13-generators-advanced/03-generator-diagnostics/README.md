# Generator Diagnostics

**Scenario:** a configuration library generates metadata for every `*Config`
class. The metadata needs a public parameterless constructor, so that is the
generator's input contract. A config with only a parameterized constructor gets
`CFG001` at its identifier and no generated file.

This is a diagnostic about the generator's own job, not a style rule. The
generator cannot construct the type it promised to describe, so it reports that
directly instead of leaving a confusing failure downstream.

**Look for:**

- `RetryConfig.Info.g.cs` is generated, using the implicit parameterless
  constructor every class gets by default;
- `CFG001` points at `TimeoutConfig`'s identifier and explains the missing
  constructor;
- `PlainSettings` is ignored because it does not match the naming contract;
- there is one generated source and one diagnostic, and both are visible in the
  same run result.
