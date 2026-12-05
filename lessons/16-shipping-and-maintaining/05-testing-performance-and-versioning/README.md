# Testing, Performance and Versioning

**Scenario:** a maintenance report for a `DateTime.Now` analyzer. The lab runs
the rule over a small scheduler, counts the work the walker did, compares four
releases, and checks release tracking.

The release table models the changes that matter to consumers:

- `1.0.0` ships `LAB1001`;
- `2.0.0` changes the ID to `LAB1002`, which is a breaking change;
- `2.1.0` adds `LAB1003`, a minor change that starts unshipped;
- `3.0.0` changes `LAB1002` from warning to error, which is also breaking.

**Look for:**

- the two findings from `DateTime.Now`, and the allowed `DateTime.UtcNow` that
  the walker does not report;
- the syntax-node count as a stable work proxy. Real performance work measures
  wall time and allocations on a representative compilation; a node count is
  deterministic and enough to show that the rule visits a bounded input;
- the breaking and minor lines from the release comparison;
- the release-tracking check: every current rule appears in shipped or
  unshipped, and every unshipped rule is current.

The lab uses a syntax walker rather than a `DiagnosticAnalyzer` so it needs no
analyzer project. The descriptor is only a formatting object for the report, so
the project suppresses RS2008 (release tracking) locally. The maintenance
decisions are the same: prove the behavior, measure the work, and version the
rule honestly.
