# Symbol Visitors: Reading Declarations

**Scenario:** an API digest lists the public surface of a settings type and its
base type for a release note.

This is not an exercise solution. A small `SymbolVisitor` handles each member
kind, and the top-level code decides which types and members to visit. The
visitor itself traverses nothing.

**Look for:**

- properties, a method, an event and a nested type each routed to their own
  `Visit...` override;
- the inherited `SettingsBase.Source` property appearing after the caller adds the
  base type to the walk;
- property accessors not showing up as separate `method` rows;
- the caller driving `GetMembers()` and filtering implicit and non-public members.
