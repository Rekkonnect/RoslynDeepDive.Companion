#!/usr/bin/env python3
"""Smoke-run every implemented lesson lab and report failures."""
from __future__ import annotations

import argparse
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--filter", default="")
    parser.add_argument("--timeout", type=int, default=120)
    args = parser.parse_args()

    projects = sorted((ROOT / "lessons").glob("*/*/*.csproj"))
    failures = []
    for project in projects:
        if args.filter and args.filter not in str(project):
            continue
        if not (project.parent / "Program.cs").exists():
            continue
        rel = project.relative_to(ROOT)
        print(f"run {rel}")
        try:
            result = subprocess.run(
                ["dotnet", "run", "--project", str(project), "--no-build"],
                cwd=ROOT,
                capture_output=True,
                text=True,
                timeout=args.timeout,
            )
        except subprocess.TimeoutExpired:
            failures.append((rel, "timeout"))
            print("  FAIL timeout")
            continue
        if result.returncode != 0:
            failures.append((rel, result.stderr.strip().splitlines()[-1] if result.stderr.strip() else "exit " + str(result.returncode)))
            print(f"  FAIL exit {result.returncode}")
            if result.stderr.strip():
                print("  " + result.stderr.strip().splitlines()[-1])
        else:
            first = next((line for line in result.stdout.splitlines() if line.strip()), "")
            print(f"  OK {first[:100]}")

    print(f"\n{len(failures)} failure(s)")
    for project, reason in failures:
        print(f"  {project}: {reason}")
    return 1 if failures else 0


if __name__ == "__main__":
    raise SystemExit(main())
