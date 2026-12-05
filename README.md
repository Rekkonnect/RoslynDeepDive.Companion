# Roslyn Deep Dive Companion

Runnable companion labs for **Roslyn Deep Dive**. Every lesson in the course has
its own small console project here, built around a common use case rather than
the exercise solution. The labs are for exploring the APIs, changing the inputs,
and seeing what the compiler and the IDE services actually do.

## What this repo is

- One project per course lesson, in the same chapter/lesson order.
- A common, independent scenario for each lesson, not the paid exercise
  solution.
- Shared helpers for compiling, formatting and workspace setup.
- Only the packages a lab needs; versions are pinned centrally.
- A repo-local analyzer checks every lesson for `LessonConsole.Header`, at least
  one `LessonConsole.Result`, and no direct `System.Console` calls. Its xUnit
  tests cover the happy path and each violation.

## What this repo is not

- It is not the course. It does not contain the lesson text, quizzes or paid
  exercise solutions.
- It is not a replacement for the course's tests. The labs are exploratory; the
  course exercises are the graded path.

## Lesson map

The lab map is in [docs/lesson-map.md](docs/lesson-map.md); the manifest in
`lessons/manifest.json` names every project and its scenario.

## Known limitations

- The mixed-language chapter uses C# project and metadata boundaries because the
  Visual Basic compiler packages are not part of the shared package set. The
  lesson READMEs state this. Adding `Microsoft.CodeAnalysis.VisualBasic` would
  allow literal VB labs later.
- `16-shipping-and-maintaining/06-test-fixture-apis` uses the real testing
  fixture. Its pinned test graph carries two package advisories, so that lab
  suppresses the test-only `NU1902`/`NU1903` warnings locally; no production
  code suppresses security warnings.
- The labs are exploratory in-process hosts. They do not load packages through
  MSBuild or the IDE; the course teaches those host paths, while the labs keep
  the APIs runnable.
- The navigation and renaming labs use `SymbolFinder` and `Renamer`. The
  browser-hosted course runner cannot execute their reference search, so the
  matching course lessons are quizzes; the labs run on desktop or server .NET.

## Quality gate

Every lesson build runs the `RDD0001`/`RDD0002`/`RDD0003` analyzer. The analyzer
tests cover a complete lab, a missing header, a missing result, a direct
`System.Console` call, and a lab with both calls missing:

```powershell
dotnet test tests/RoslynDeepDive.Companion.Analyzers.Tests
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`).
- No external services, no network access, no API keys.

## Quick start

```powershell
dotnet build RoslynDeepDive.Companion.sln
dotnet run --project lessons/01-introduction/01-introduction-to-roslyn
dotnet run --project lessons/01-introduction/02-syntax-and-semantics
dotnet run --project lessons/01-introduction/03-the-roslyn-tooling-landscape
```

Each lab prints a short, deterministic report. Read the lab's `README.md` for
the scenario and what to look for, then change the source string or the
parameters and run it again. Inside a lesson folder, the command is simply
`dotnet run`.

## Layout

```text
lessons/
  01-introduction/
    01-introduction-to-roslyn/
      Program.cs
      README.md
      RoslynDeepDive.Companion.Lessons.IntroductionToRoslyn.csproj
src/
  Analyzers/
    RoslynDeepDive.Companion.Analyzers/   repo-local lab correctness analyzer
  Shared/
    RoslynDeepDive.Companion.Shared/      console vocabulary
    RoslynDeepDive.Companion.Roslyn/      parsing and compilation helpers
    RoslynDeepDive.Companion.Workspaces/  workspace and code-action helpers
tests/
  RoslynDeepDive.Companion.Analyzers.Tests/
docs/
  lesson-map.md
scripts/
  generate_manifest.py
  integrate_labs.py
  run_all_labs.py
```

## Package policy

`Directory.Packages.props` is the only place a package version is written. A
lesson project references the shared helper it needs and adds a package only
when the helper does not already provide it:

- syntax and semantic labs reference `RoslynDeepDive.Companion.Roslyn`;
- workspace, code-fix and refactoring labs reference
  `RoslynDeepDive.Companion.Workspaces`;
- analyzer and generator labs add only the Roslyn packages they use;
- packaging and MSBuild labs stay on plain .NET.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). The short version: one lab per lesson,
a different common use case, deterministic output, a runnable project, and no
copied course text or exercise solutions.

## License

MIT. See [LICENSE](LICENSE).
