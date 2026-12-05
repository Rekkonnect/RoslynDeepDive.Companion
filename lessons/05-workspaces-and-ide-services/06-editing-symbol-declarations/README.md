# Editing Every Declaration

**Scenario:** an API-cleanup tool hides a legacy partial type from IntelliSense by
adding `[EditorBrowsable(Never)]` to every file that declares it.

This is not an exercise solution. It resolves the type from the project's
compilation, then uses `SymbolEditor.EditAllDeclarationsAsync` so each partial
declaration receives the attribute through the document editor for its own file.

**Look for:**

- one `EditorBrowsable` attribute in `LegacyClock.Part1.cs` and one in
  `LegacyClock.Part2.cs`;
- the attribute added without naming either file in the editing code;
- the symbol lookup by metadata name coming from the compilation, not from text;
- documents that do not declare the symbol staying untouched.
