# Introduction to Roslyn

**Scenario:** read one small C# file as Roslyn sees it: the syntax tree first, then
the semantic model.

This is not an exercise solution. It is a runnable tour of the two views every
Roslyn tool chooses between. The source is a greeting service; the interesting
part is that the same file has a tree shape and a symbol graph.

**Look for:**

- the root kind, node count and token count from the syntax tree;
- the class and method symbols from the semantic model;
- the contrast between "what the text looks like" and "what the compiler knows".
