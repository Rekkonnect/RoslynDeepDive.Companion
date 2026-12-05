# One Solution, Several Languages

**Scenario:** a solution holds a contracts project and an application project.
The application references the contracts project; Roslyn builds one compilation
per project and resolves the reference from the other project's output.

The lab makes the boundary visible:

- `Project.Language` is a property of each project, and the workspace uses the
  language's parser for that project's documents;
- the application's compilation does not reparse the contracts source; it sees
  `Billing.Contracts.Invoice` as a referenced symbol;
- a workspace project reference can reuse the referenced compilation, so the two
  views may be the same symbol instance. The next lab emits an image instead and
  shows the separate symbol graph a package or compiled output creates.

This repository references only the C# compiler. A real mixed-language solution
would add a Visual Basic project, and the same project-reference boundary would
carry the VB project's compiled output. The `LanguageNames.VisualBasic` value is
printed to show the project-language API, but the lab does not load the VB
parser.

**Look for:**

- the two project languages and the project-reference count;
- the contracts project has one document, assembly `Billing.Contracts`, and no
  compilation errors;
- the same fully qualified type name on both sides;
- `same symbol instance: True`, which shows that a workspace project reference
  can share the referenced compilation. The next lab uses an emitted image,
  where the symbol graphs are separate.
