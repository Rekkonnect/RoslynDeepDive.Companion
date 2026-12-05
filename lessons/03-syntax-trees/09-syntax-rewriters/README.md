# Syntax Rewriters

**Scenario:** migrate a validator's null checks from `== null` and `!= null` to
the pattern forms `is null` and `is not null`. The rewriter runs bottom-up, replaces
each matching binary expression, and leaves the original tree untouched.

**Look for:**

- the three rewritten checks, including the one inside an `&&` condition;
- the original tree still containing `== null`;
- normalized output produced from the new root;
- the rewrite count reported by the rewriter.
