# A Custom Fix All Provider

**Scenario:** a style rule wants braces around every `using` body. One document
contains two nested single-statement `using` statements; another has one simple
body and one already braced body. A custom fix-all annotates every target `using`
statement, then rewrites each document once. The nested edit and the outer edit
compose correctly.

**Look for:**

- three diagnostics: two nested targets in `Streams.cs`, one in `Handles.cs`;
- both nested `using` bodies braced without losing the inner edit;
- the already braced body left alone;
- no `TextChange` merge anywhere in the provider.

`BatchFixer` computes every fix from the same solution and merges text changes,
so the outer fix's replacement text would overlap the inner fix. The custom
provider avoids that: `SyntaxAnnotation` marks which nodes to change, and
`CSharpSyntaxRewriter` visits children before parents. The inner `using` is
rewritten first, and the outer override sees the already-rewritten child.
Documents are independent here, so the provider visits them in ordinal name
order and merges the changed roots into one solution.
