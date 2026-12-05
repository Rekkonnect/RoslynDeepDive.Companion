# Source Output and Hint Names

**Scenario:** a finance library wants an audit marker it can apply to its
models. The generator publishes the marker attribute itself in
post-initialization output, then reads it back with
`ForAttributeWithMetadataName`. A marked partial class receives a generated
manifest; a marked non-partial class gets a diagnostic instead.

The lab uses one marker for two different outcomes, so the source output
callback shows both jobs: `AddSource` with a stable hint name, and
`ReportDiagnostic` when the input does not meet the contract.

**Look for:**

- one manifest, `Invoice.Audit.g.cs`, plus the shared `AuditedAttribute.g.cs`
  that post-initialization output adds to every compilation;
- `AUD001` at `Receipt`'s identifier, because `Receipt` is marked but not
  partial;
- `Draft` is ignored because it does not carry the marker;
- the marker type is generated before the pipeline runs, so the consumer only
  writes `using Companion.Audit;` and `[Audited]`.
