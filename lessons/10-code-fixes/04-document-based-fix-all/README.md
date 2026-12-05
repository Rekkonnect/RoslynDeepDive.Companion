# Document-Based Fix All

**Scenario:** a design rule wants classes sealed unless they are abstract,
static, or already sealed. The project has three documents: two contain
candidate classes and one contains only an interface. A document-based fix-all
provider seals the candidates in one pass per document.

**Look for:**

- one diagnostic in `Inventory.cs`, two in `Pricing.cs`, none in `Contracts.cs`;
- a project-scoped fix all that changes only the two documents with candidates;
- `Contracts.cs` reported as unchanged because its callback returns `null`.

`DocumentBasedFixAllProvider` computes the diagnostics for the project, buckets
them by document, and calls `FixAllAsync` once per document. The base class then
merges the changed documents. There is no text-change merger because each
document has one owner. The model is valid only when every fix stays inside its
own document; a fix that renames a symbol across files needs a custom provider.
