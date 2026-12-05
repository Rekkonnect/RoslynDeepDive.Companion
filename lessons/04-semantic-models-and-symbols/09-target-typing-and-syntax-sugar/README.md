# Target Typing and Syntax Sugar

**Scenario:** a modernization review prints what the compiler supplies to the
target-typed and sugar-heavy lines of a settings loader.

This is not an exercise solution. It reads the same constructs from three angles:
the syntax kind, `Type` versus `ConvertedType`, and the bound operation. A
`foreach` statement is included to show a construct with no expression type or
conversion at all.

**Look for:**

- target-typed `new(...)` reporting `Endpoint` for both types and an
  `ObjectCreation` conversion;
- the collection expression with no `Type` of its own but a
  `List<string>` `ConvertedType`;
- `with` as a `With` operation and an identity conversion;
- `30` converting to `long` numerically, while `42` boxes into `object`;
- the `foreach` statement reporting `none` for type, converted type and
  conversion while its operation is still `ForEachLoop`.
