# Practical Tooling Rules

**Scenario:** a pre-ship audit for a Roslyn tool. The lab checks two rules with
the compiler and records four more as architectural choices.

**Range variables bind at the use site.** A query uses a custom `Where` that
returns `IEnumerable<Dog>` and a custom `OrderBy` that takes `Func<Dog, int>`.
The range variable `animal` is `Animal` in the `where` clause and `Dog` in the
`orderby` clause. The symbol is the same, but its type is a property of the use,
not of the symbol.

**The target language version is part of the input.** The lab parses a collection
expression with C# 11 and with C# 15. The C# 11 compilation reports the feature
error; the C# 15 compilation does not. A tool that rewrites or generates code
must fit the target project's `LangVersion`, not the version the tool was built
with.

The policy checklist records the rest of the chapter's rules:

- compiler-loaded code targets `netstandard2.0`;
- shared helpers ship as one versioned library, not as copied source;
- generated text chooses `\n` explicitly;
- a generator reports failures in its own input contract;
- an analyzer owns configurable policy and code fixes;
- new generator work uses the incremental pipeline.

**Look for:**

- the two different type names for the same range variable;
- the C# 11 feature error and the clean C# 15 result;
- the checklist as a list of decisions to review, not as a test that can prove
  them.
