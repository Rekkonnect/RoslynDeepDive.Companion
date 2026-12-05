# Binding and Overload Resolution

**Scenario:** a review helper audits calls to a rate-card formatter and asks the
semantic model which overload each argument list selected, including a call that
does not bind.

This is not an exercise solution. The interesting part is that the call syntax is
the same for every line; only binding distinguishes the `int`, `double` and
`string` overloads.

**Look for:**

- the argument type next to each call and the method that won;
- `3L` selecting the `double` overload through an implicit numeric conversion;
- the `true` call reporting `OverloadResolutionFailure` with all candidates listed;
- the candidate list that remains available even when no symbol wins.
