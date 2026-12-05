# Classification and Semantic Highlighting

**Scenario:** an invoice formatter has a type, a method, a parameter, a local, a
string literal and a number. The lab asks the classification service what each
span means, then prints the raw token kind next to the returned category.

This is not the course exercise. It uses a different source and prints a small
table rather than returning a single `kind|classification` pair.

**Look for:**

- `var`, `InvoiceFormatter` and `Format` are all `IdentifierToken`, yet the
  categories are `keyword`, `class name` and `method name`;
- `amount` classifies as `parameter name` and `label` as `local name`;
- the classifier returns category names such as `string` and `number`; the
  editor, not Roslyn, decides which color those names receive.
