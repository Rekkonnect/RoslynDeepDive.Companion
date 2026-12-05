# From IL to the JIT

**Scenario:** compile a portable postage calculator with Roslyn, load the emitted
assembly, and inspect the boundary between compiler and runtime. Roslyn writes IL
and metadata; the JIT produces native code when the method is prepared.

**Look for:**

- the assembly name and IL byte count from Roslyn's output;
- the explicit statement that the file contains no native code;
- the native entry point being ready after `PrepareMethod`;
- the invocation results computed by the JIT-compiled method.

The lab prints only whether the function pointer is non-zero, not its value, so the
report stays stable across runs.
