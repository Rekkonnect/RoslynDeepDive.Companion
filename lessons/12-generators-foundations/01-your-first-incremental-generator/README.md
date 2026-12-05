# Your First Incremental Generator

**Scenario:** a ticket system declares several enums. A generator walks the enum
declarations and emits a small catalog type for each one, so the rest of the
application can list status names without reflection.

The pipeline is two steps: a syntax provider finds `EnumDeclarationSyntax` nodes,
and a source output writes one generated file per enum. The value carried between
the steps is a record holding the enum name and its comma-joined member names, so
unchanged enums compare equal on the next run.

**Look for:**

- two generated files, one per enum, and the class names they declare;
- the member names in the generated `Names` array;
- the `Ticket` class does not appear in the output because the predicate only
  accepts enums;
- the generator runs in-process through `CSharpGeneratorDriver`; there is no
  MSBuild or IDE step.
