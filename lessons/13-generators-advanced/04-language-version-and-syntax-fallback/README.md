# Language Version and Syntax Fallback

**Scenario:** a generator emits a snapshot type for each state class. It runs
four times, once per target language version, and chooses the newest shape the
target can parse: a `readonly record struct` under C# 10 or newer, a
`readonly struct` with a read-only property under C# 7.3, and a `GEN1002`
diagnostic under C# 7.0 where no equivalent exists.

Generated source is parsed under the consumer's `LangVersion`. Emitting `record
struct` into a C# 7.3 project would fail, so the generator reads
`ParseOptionsProvider` and branches on it before writing anything.

**Look for:**

- C# 15 and C# 10 produce a file classified as `record struct`;
- C# 7.3 produces the same hint name, but the declaration is a plain `struct`;
- C# 7.0 produces only `GEN1002` at `none`, because there is nothing valid to
  emit;
- the hint name stays stable across versions even though the syntax changes.
