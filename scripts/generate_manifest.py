#!/usr/bin/env python3
"""Regenerate lessons/manifest.json and docs/lesson-map.md from the course.

This is a maintainer tool. Learners only need the committed manifest and the
lesson projects. Set ROSLYN_COURSE to the course folder when it is not in the
default location.
"""
from __future__ import annotations

import argparse
import json
import os
import re
from pathlib import Path

import yaml

DEFAULT_COURSE = Path(os.environ.get("ROSLYN_COURSE", r"E:\work\courses\roslyn\course"))
ROOT = Path(__file__).resolve().parent.parent
MANIFEST = ROOT / "lessons" / "manifest.json"
LESSON_MAP = ROOT / "docs" / "lesson-map.md"

SCENARIOS = {
    "lesson-1": "Read one C# file as syntax and semantics.",
    "lesson-2": "Compare var and explicit int: different syntax, same type.",
    "roslyn-landscape-01": "Map each tool category to when it runs and what it produces.",
}

ACRONYMS = {
    "api": "Api",
    "csharp": "CSharp",
    "dto": "Dto",
    "il": "Il",
    "jit": "Jit",
    "lsp": "Lsp",
    "vb": "VisualBasic",
}

PROJECT_PREFIX = "RoslynDeepDive.Companion.Lessons."


def pascal_case(text: str) -> str:
    text = re.sub(r"^\d+-", "", text)
    parts = [p for p in re.split(r"[^A-Za-z0-9]+", text) if p]
    return "".join(ACRONYMS.get(p.lower(), p[:1].upper() + p[1:]) for p in parts)


def existing_project(lesson_dir: Path) -> str | None:
    projects = sorted(lesson_dir.glob("*.csproj"))
    if not projects or not (lesson_dir / "Program.cs").exists():
        return None
    return projects[0].stem


def scenario_from_readme(lesson_dir: Path) -> str:
    readme = lesson_dir / "README.md"
    if not readme.exists():
        return ""
    lines = readme.read_text(encoding="utf-8").splitlines()
    for index, line in enumerate(lines):
        stripped = line.strip()
        if not stripped.lower().startswith("**scenario:**"):
            continue
        text = stripped[len("**scenario:**"):].strip()
        for following in lines[index + 1:]:
            if not following.strip() or following.lstrip().startswith("#"):
                break
            text = f"{text} {following.strip()}".strip()
        return " ".join(text.split())
    return ""


def project_link(lesson: dict) -> str:
    display = lesson["project"]
    if display.startswith(PROJECT_PREFIX):
        display = display[len(PROJECT_PREFIX):]
    target = f"../{lesson['path']}/{lesson['project']}.csproj"
    return f"[{display}]({target})"


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--course", type=Path, default=DEFAULT_COURSE)
    args = parser.parse_args()
    course = args.course
    if not (course / "course.yaml").exists():
        raise SystemExit(f"No course.yaml at {course}")

    chapters = []
    used_names: set[str] = set()
    total = 0

    for chapter_dir in sorted(p for p in course.iterdir() if p.is_dir()):
        chapter_yaml = chapter_dir / "chapter.yaml"
        if not chapter_yaml.exists():
            continue
        chapter = yaml.safe_load(chapter_yaml.read_text(encoding="utf-8"))
        chapter_number = int(chapter_dir.name.split("-", 1)[0])
        lessons = []
        for lesson_dir in sorted(p for p in chapter_dir.iterdir() if p.is_dir()):
            lesson_yaml = lesson_dir / "lesson.yaml"
            if not lesson_yaml.exists():
                continue
            lesson = yaml.safe_load(lesson_yaml.read_text(encoding="utf-8"))
            lesson_number = int(lesson_dir.name.split("-", 1)[0])
            existing = existing_project(ROOT / "lessons" / chapter_dir.name / lesson_dir.name)
            project = existing or f"{PROJECT_PREFIX}{pascal_case(lesson_dir.name)}"
            if project in used_names:
                project = f"{project}.Ch{chapter_number:02}"
            used_names.add(project)
            total += 1
            lesson_path = ROOT / "lessons" / chapter_dir.name / lesson_dir.name
            lessons.append({
                "number": lesson_number,
                "folder": lesson_dir.name,
                "name": lesson["name"],
                "key": lesson["key"],
                "type": lesson["lesson_type"],
                "project": project,
                "path": f"lessons/{lesson_dir.relative_to(course).as_posix()}",
                "scenario": SCENARIOS.get(lesson["key"], "") or scenario_from_readme(lesson_path),
            })
        chapters.append({
            "number": chapter_number,
            "folder": chapter_dir.name,
            "name": chapter["name"],
            "lessons": lessons,
        })

    manifest = {
        "generatedFrom": "roslyn/course",
        "lessonCount": total,
        "chapters": chapters,
    }
    MANIFEST.parent.mkdir(parents=True, exist_ok=True)
    MANIFEST.write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

    lines = [
        "# Lesson map",
        "",
        "Every course lesson has exactly one companion project. Each chapter has",
        "its own table; the project link opens the lesson's `.csproj`.",
        "",
    ]
    for chapter in chapters:
        lines.append(f"## {chapter['number']:02} {chapter['name']}")
        lines.append("")
        lines.append("| Lesson | Type | Project |")
        lines.append("| --- | --- | --- |")
        for lesson in chapter["lessons"]:
            lines.append(
                f"| {lesson['number']:02} {lesson['name']} | {lesson['type']} | "
                f"{project_link(lesson)} |"
            )
        lines.append("")
    LESSON_MAP.write_text("\n".join(lines).rstrip() + "\n", encoding="utf-8")
    print(f"Wrote {MANIFEST} and {LESSON_MAP} ({total} lessons)")


if __name__ == "__main__":
    main()
