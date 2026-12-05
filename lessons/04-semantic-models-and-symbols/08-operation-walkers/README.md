# Operation Walkers: Following Calls Through a Body

**Scenario:** an allocation and call audit for a pricing method, so a reviewer can
see everything a body contains before it runs.

This is not an exercise solution. The walker records invocations and object
creations, calls `base` after each one, and reports source positions. It shows
that a walk reaches nested arguments and deferred bodies that a flat syntax scan
tends to miss.

**Look for:**

- the object creation and every call in source order;
- `Math.Max` inside the local function and `Console.WriteLine` inside the lambda;
- delegate invocations such as the `Func` and `Action` calls, with their resolved
  target methods;
- the base calls that keep the traversal going into arguments and bodies.
