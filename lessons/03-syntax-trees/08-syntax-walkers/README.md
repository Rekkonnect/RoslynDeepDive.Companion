# Syntax Walkers

**Scenario:** audit the return paths of a pricing class. A walker collects returns
for each method, but stops at lambdas and local functions because their returns
belong to those deferred bodies, not to the surrounding method.

**Look for:**

- the plain subtree query counting every return, including deferred bodies;
- the walker's smaller, per-method count and positions;
- the skipped-lambda and skipped-local-function counts;
- the difference between the `Quote` and `Count` methods.
