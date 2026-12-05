# Renaming Symbols

**Scenario:** a billing service has an `Invoice` type used in a field access, an
object creation, a comment and a string. `Renamer` changes the type and every
binding to `Statement`, including the comment and the string because the options
ask for them.

This lab is the runnable path for the course quiz. `Renamer` uses the same
reference index as `SymbolFinder`, and that index cannot start in a
browser-hosted runner; the lab runs on desktop or server .NET.

**Look for:**

- `SymbolFinder.FindSymbolAtPositionAsync` binding the class name;
- `Renamer.RenameSymbolAsync` returning a new solution;
- `RenameInComments` and `RenameInStrings` changing the comment and the string;
- both documents reporting `changed`;
- the original solution remaining untouched until `TryApplyChanges`.
