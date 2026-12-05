# Writing a Suppressor

**Scenario:** an analyzer flags every `Thread.Sleep` call. A retry policy is the
one place where blocking is deliberate, and its `Execute` method is marked with
`[RetryBackoff(200)]`. The suppressor removes the report there and leaves every
other sleep alone.

**Look for:**

- two `LAB3001` reports from the analyzer;
- one suppression, with the `SP3001` justification;
- the remaining report in `Startup.Warmup`;
- the three kinds of evidence in the derived rule: the invocation syntax, the
  resolved `IInvocationOperation` that proves the call is
  `System.Threading.Thread.Sleep`, and the enclosing method symbol with its
  attribute.

The attribute is checked on the *enclosing* symbol, so a call inside a lambda or
local function is not covered by the method's attribute. That is the same scope
question the suppressor has to answer explicitly; the driver does not answer it.
