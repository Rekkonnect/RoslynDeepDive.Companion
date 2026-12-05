# Testing a Generator

**Scenario:** a service catalog generator runs against three small inputs. The
lab is a hand-rolled test harness: each case records the hint name and the exact
text the generator must produce, then compares the real output with that record.

Printing generated code and deciding it looks right is not a test; the decision
is not recorded. Here the expectation is data in the program, so a later change
to the generator fails the run. The lab exits with a non-zero code when a case
fails, which is what a build would see.

**Look for:**

- `IOrderService` and `IClockService` each produce one contract file with the
  expected member count;
- `IRepository<T>` produces nothing because its name does not end in `Service`;
- every case prints `PASS`, and the summary reports zero failures;
- the hint name is checked separately from the text, because both are part of
  the generated file's identity.
