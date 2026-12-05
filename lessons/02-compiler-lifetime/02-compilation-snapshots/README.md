# Compilation Snapshots

**Scenario:** model a two-project solution where `Reporting` references `Contracts`
through an in-memory metadata reference. Rename a property in `Contracts`, then
observe that the existing `Reporting` snapshot keeps binding the old name while a
new `Reporting` snapshot sees the new contract.

**Look for:**

- the reference kind (`CSharpCompilationReference`) that keeps the project reference live;
- the old snapshot's zero errors after `Contracts` changes;
- the new snapshot's `CS1061` until its source is updated;
- the declaring assembly on the bound member symbol.
