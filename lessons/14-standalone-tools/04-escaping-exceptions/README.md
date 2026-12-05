# The Raid Boss: Escaping Exceptions

**Scenario:** a payment gateway calls validation, charging, auditing and refund
helpers. The lab asks a question that no single Roslyn API answers: which
exception types can escape `ProcessPayment`?

It uses the operation tree, because operations are bound. An `IThrowOperation`
gives the thrown expression, `IInvocationOperation.TargetMethod` gives the
callee, and `ITryOperation` / `ICatchClauseOperation` give the catches above a
throw or a call site.

The source is built to exercise the rules:

- `Validate` throws `ArgumentOutOfRangeException`; nothing catches it.
- `Charge` throws `InvalidOperationException` inside a matching `catch`; it does
  not escape.
- `Charge` calls a virtual `Notify`; the override in `AuditGateway` throws
  `NotSupportedException`, so the override contributes.
- `Audit` recurses and throws when its depth reaches zero; the path set stops
  the second visit.
- `Refund` throws `TimeoutException` and `HttpRequestException`; the call site
  catches only `HttpRequestException`, so `TimeoutException` escapes.

**Look for:**

- one line per escaping type and origin;
- `methods analyzed: 7`, including both `Notify` bodies;
- the absence of the two caught exceptions;
- why this is a conservative over-approximation: it follows bodies, not values,
  ignores filtered catches, and cannot see throws inside BCL methods.

The output is sorted by origin and then by type so it is stable. The lab skips
delegates and local functions, because it cannot know when they run. A bare
`throw;` takes the nearest enclosing catch type, and a filtered catch is treated
as not handled, so the result stays conservative.
