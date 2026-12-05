# SuppressionDescriptor and the Derived Rule

**Scenario:** an API-surface analyzer reports missing documentation on public
methods. A suppressor declares which diagnostics it can remove: it may suppress
the missing-documentation report on an override, because the override inherits
the documentation contract from its base declaration. The lab prints the
descriptor itself and the suppression record the driver keeps.

**Look for:**

- the descriptor's `Id`, `SuppressedDiagnosticId` and justification;
- the suppressor being offered only the `LAB2101` warnings — `LAB2102` has no
  descriptor, and `LAB2103` is an `Error`, so the driver never offers it;
- one suppression on `PdfRenderer.Render`, found through
  `IMethodSymbol.OverriddenMethod`;
- the remaining report counts and the recorded suppression.

A suppressor's rule is derived from the analyzer's rule: it describes the case
where the analyzer's report should not stand. The justification travels with
the suppression so a reviewer can audit the exception.
