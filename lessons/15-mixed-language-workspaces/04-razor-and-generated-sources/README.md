# Razor and Other Generated Sources

**Scenario:** a view file, `Dashboard.cshtml`, contains markup and an embedded
`@Model.TotalDue` expression. The lab does two things a tool that works on Razor
has to understand:

1. It adds the `.cshtml` file to a C# project as an ordinary document. The
   project's language parses it as C#, so the markup is a pile of syntax errors.
   Roslyn does not have a Razor parser.
2. It compiles the C# that a Razor build would generate, including a
   `#line 2 "Dashboard.cshtml"` directive. The generated code contains a
   deliberate error, and the compiler reports it against the view's line.

**Look for:**

- the project language and the document name: the document is still parsed as
  C#, not as Razor;
- the syntax-error count from the raw `.cshtml` file;
- the compiler error in the generated code and the `Dashboard.cshtml:2:…`
  location the line directive produces;
- the contrast between `GetMappedLineSpan()` and the physical generated
  location; `Display.Location` uses the physical span, so a tool that wants the
  view position must ask for the mapped span;
- why a tool reads generated documents through the workspace instead of looking
  for a `.cshtml` file on disk: the generated file is not the view.

This lab writes the generated C# by hand. A Razor SDK build produces the same
kind of document, with the same line mapping, from the same view.
