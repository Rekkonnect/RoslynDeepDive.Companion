# Red-Green Architecture

**Scenario:** look at the same syntax tree twice. The red wrappers are cached, so
the root and a class node come back as the same instances. Parsing the same text
again produces a new tree with new wrappers, though the syntax is equivalent.

**Look for:**

- reference equality for the root and for repeated child access;
- the parent chain from a token up to the compilation unit;
- a second parse being a different tree but an equivalent one;
- the internal `GreenNode` type not being public.

The green tree is the immutable data behind the public red view. The lab uses
reflection only to show that the green type is not part of the public surface.
