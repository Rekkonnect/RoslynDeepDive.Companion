# Lowering

**Scenario:** compile a small telemetry class that uses `async`, `yield return` and
a capturing lambda. Lowering has no public API, so the lab emits the assembly,
loads it, and inspects the types and method bodies the compiler actually produced.

**Look for:**

- the hand-written type and method counts versus the emitted type count;
- the compiler-generated names for the async state machine, iterator state machine
  and closure display class;
- the `compiler-generated` and `nested` markers on those types;
- the plain method's IL size, locals and stack depth.

The generated type names are an implementation detail. Do not build a tool that
depends on their exact spelling.
