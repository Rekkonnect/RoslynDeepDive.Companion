#!/usr/bin/env python3
"""Add every lesson project to the solution, then optionally build it.

The chapter workers create lesson folders without touching the solution. Run
this after they finish; it is idempotent.
"""
from __future__ import annotations

import argparse
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SLN = ROOT / "RoslynDeepDive.Companion.sln"


def solution_text() -> str:
    return SLN.read_text(encoding="utf-8")


def relative_sln_path(project: Path) -> str:
    return str(project.relative_to(ROOT)).replace("/", "\\")


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--build", action="store_true")
    parser.add_argument("--configuration", default="Debug")
    args = parser.parse_args()

    projects = sorted(
        project
        for project in (ROOT / "lessons").glob("*/*/*.csproj")
        if (project.parent / "Program.cs").exists()
    )
    text = solution_text()
    missing = [p for p in projects if f'"{relative_sln_path(p)}"' not in text]
    print(f"lesson projects: {len(projects)}; missing from solution: {len(missing)}")

    for project in missing:
        print(f"add {project.relative_to(ROOT)}")
        subprocess.run(
            [
                "dotnet",
                "sln",
                str(SLN),
                "add",
                "--in-root",
                "--include-references",
                "false",
                str(project),
            ],
            cwd=ROOT,
            check=True,
        )

    if args.build:
        print(f"build {SLN.name} ({args.configuration})")
        subprocess.run(
            ["dotnet", "build", str(SLN), "-c", args.configuration, "-v", "minimal"],
            cwd=ROOT,
            check=True,
        )

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
