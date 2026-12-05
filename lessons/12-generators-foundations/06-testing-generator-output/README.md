# Testing Generator Output

**Scenario:** a generator emits a summary class for each `*Snapshot` type. This
lab records what the generated file must be — hint name, exact text and checksum
algorithm — and compares the real output against that record.

The interesting part is that text equality alone is not enough. The same text
hashed with SHA-1 and with SHA-256 produces different checksum bytes, and a test
that compares generated sources includes the checksum. The lab prints both the
algorithm and a short hash prefix, then shows a stale expectation failing.

**Look for:**

- the generated hint is `OrderSnapshot.Summary.g.cs`;
- the text matches the expected file;
- the generated source and the expected `SourceText` both report `Sha256` and
  the same checksum;
- the same text under `SourceHashAlgorithm.Sha1` does not match;
- a stale expectation with a different class name fails both the text and the
  checksum comparison.
