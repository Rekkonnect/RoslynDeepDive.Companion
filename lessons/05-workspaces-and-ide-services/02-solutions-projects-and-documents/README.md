# Solutions, Projects and Documents

**Scenario:** a build doctor explains why an app project cannot see a pricing
project that lives in the same solution, then adds the missing project reference.

This is not an exercise solution. It creates two projects in an in-memory
workspace, compiles the app before and after adding a `ProjectReference`, and
shows the compiler error that disappears.

**Look for:**

- one `CS0103` error before the reference, with its location in `Checkout.cs`;
- zero errors after `ProjectReference` is added and the solution is applied;
- the project-reference count on the app project;
- the reminder that metadata references and project references are separate
  concepts.
