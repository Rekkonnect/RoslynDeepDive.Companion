# Syntax Providers and Pipelines

**Scenario:** a small order service describes its operations as positional
records. The generator turns every command record with at least one parameter
into a metadata class the service can inspect at run time.

The pipeline makes the three stages visible: a predicate selects record
declarations, a transform projects each one into a value-equatable
`CommandInfo`, and `Where` drops commands with no parameters before the source
output runs.

**Look for:**

- two generated files, for `CreateOrderCommand` and `CancelOrderCommand`;
- `EmptyCommand` is filtered out even though it is a record;
- `OrderService` never enters the pipeline because it is a class;
- each description is the command name and its positional parameter count, and
  the file order matches source order.
