# Identifiers That Change Meaning

**Scenario:** a name-migration tool takes identifiers as a Visual Basic project
writes them and produces the C# spelling. It models both language rules that
matter when a name crosses the boundary:

- Visual Basic brackets a keyword to use it as a name, as in `[Module]`; C#
  escapes a reserved keyword with `@`, as in `@class`.
- C# is case-sensitive; Visual Basic is not. `Order` and `order` are two names in
  C# and one name in Visual Basic.

The tool strips Visual Basic brackets, then asks `SyntaxFacts.GetKeywordKind`
whether the remaining text is a reserved C# keyword. Contextual keywords such as
`var` are not reserved, so they are not escaped. The lab then adds a C# class
with every ported name to an in-memory workspace and checks that its syntax tree
has no errors.

**Look for:**

- `[Module]` becomes `Module`, not `@Module`: it is a Visual Basic keyword, not a
  C# one;
- `class` becomes `@class`, while `Class` stays as written;
- `var` and `Await` stay unescaped because they are contextual, not reserved;
- the case-insensitive collision groups: `Class`/`class`, `Order`/`order`, and
  `value`/`Value`;
- why the reverse direction needs the Visual Basic keyword table and bracket
  escaping rather than this one.
