# The Shape of a Rule

**Scenario:** one naming rule says a parameter named `cancellationToken` must
have type `CancellationToken`. The lab implements that same rule three times:
from token text, from a bound parameter symbol, and from a parameter-reference
operation.

This is not an exercise solution. The rule is about cancellation-token
parameters rather than non-public field names, and the three implementations are
run side by side so their coverage can be compared.

**Look for:**

- the syntax version reporting four parameters, including a false positive on
  the fully qualified `System.Threading.CancellationToken` spelling;
- the symbol version reporting three declarations, including the unused
  parameter in `Stop`;
- the operation version reporting only the one use in `Poll`, because operations
  fire at references rather than declarations;
- why the cheapest evidence that can decide is the right first choice.
