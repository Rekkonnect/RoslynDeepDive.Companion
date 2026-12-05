# The Workspace Model

**Scenario:** a scratchpad host adds a second file and demonstrates the difference
between an edited solution value and the workspace's live state.

This is not an exercise solution. It uses an in-memory `AdhocWorkspace`, takes its
`CurrentSolution`, adds a document without applying it, then applies the pending
solution and confirms the new document exists.

**Look for:**

- the document count before the edit, in the pending solution and in the
  workspace before `TryApplyChanges`;
- `same solution object` being `False`, because every edit returns a new value;
- `TryApplyChanges` returning `True` and the workspace document list growing;
- the `Greeting.cs` and `Notes.cs` names in ordinal order.
