# Contributing a lab

One course lesson, one runnable project. The goal is a **common use case** that
lets a learner explore the APIs, not a copy of the paid exercise or its
solution.

## Rules

1. **One project, one lesson.** Use the folder from `lessons/manifest.json`.
   Keep the project name in the manifest.
2. **A different scenario.** Do not copy the course's starter, solution, test
   inputs or expected output. Pick a small, realistic use case in the same
   subject area and write new code.
3. **Only the packages you need.** Reference `RoslynDeepDive.Companion.Roslyn`
   for parsing/compilation, `RoslynDeepDive.Companion.Workspaces` for workspace
   and code-action work, and add a `PackageReference` only when the shared
   helper does not provide it. Never add a version to a lesson project; pin it
   in `Directory.Packages.props`.
4. **Runnable and deterministic.** `dotnet run --project <path>` must succeed
   and print a short report. No network, random values, current time or file
   system reads; the output should be stable across runs.
5. **Small and readable.** Prefer one file and 20–80 lines. Use the shared
   `LessonConsole`, `CompilationFactory`, `Display`, `WorkspaceFactory` and
   `CodeActionRunner` helpers. Comment only where the Roslyn API needs it.
6. **No course text or solutions.** The paid course keeps the teaching text,
   quizzes and exercise solutions. The lab README states the scenario and what
   to look for, not the lesson itself.
7. **Warnings are errors.** The repo builds with `TreatWarningsAsErrors=true`
   and nullable enabled. Keep it clean.
8. **Use the shared console.** Every lab calls `LessonConsole.Header` and at
   least one `LessonConsole.Result`, and never calls `System.Console` directly.
   The repo-local `RDD0001`/`RDD0002`/`RDD0003` analyzer enforces this on every
   lesson build; its tests are in `tests/RoslynDeepDive.Companion.Analyzers.Tests`.
9. **Annotate C# source literals.** Put `//lang=C#` above a raw string literal
   that contains C# source. The shared parse/compile/workspace entry points also
   carry `[StringSyntax("C#")]` for direct arguments.

## Add the project

```powershell
dotnet new console -n <ProjectName> -o lessons/<chapter>/<lesson>
dotnet sln RoslynDeepDive.Companion.sln add --in-root lessons/<chapter>/<lesson>/<ProjectName>.csproj
```

Add a `README.md` with:

- the scenario;
- what to look for;
- the `dotnet run --project ...` command.

Add or update the lesson entry in `lessons/manifest.json` (or run
`python scripts/generate_manifest.py` from a checkout that also has the course).
The generator also writes the per-chapter lesson map, using the scenario from
the lesson README. Then run:

```powershell
dotnet build RoslynDeepDive.Companion.sln
dotnet run --project lessons/<chapter>/<lesson>
```

## What belongs where

- Syntax-only: `CompilationFactory.Parse`.
- Compilation and binding: `CompilationFactory.CreateWithTree`.
- Workspaces and documents: `WorkspaceFactory.Create`.
- Code actions: register the action, then use `CodeActionRunner`.
- Analyzers and generators: build a small in-process compilation and run the
  tool; do not require MSBuild or the IDE.
- Packaging/MSBuild: a plain console project that computes or validates the
  scenario; no Roslyn package is required.

By contributing, you agree that the code is licensed under the repository's MIT
license.
