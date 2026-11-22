"""Writes a Markdown summary of Cobertura coverage reports, one row per project.

Usage: coverage-summary.py <title> <report.xml> [<report.xml> ...]

Reports produced by different test runs are merged line by line, so a file
covered by several test projects is counted once. The summary is appended to
the GitHub Actions job summary when GITHUB_STEP_SUMMARY is set, and printed to
standard output otherwise.
"""

import os
import re
import sys
import xml.etree.ElementTree as ElementTree
from collections.abc import Iterable
from dataclasses import dataclass, field
from pathlib import Path

PROJECT_MARKERS = ("*.csproj", "ng-package.json", "tsconfig.app.json")
CONDITION_COVERAGE = re.compile(r"\((\d+)/(\d+)\)")
OTHER_GROUP = "(other)"


@dataclass
class LineHits:
    """Coverage of one source line, merged across reports."""

    hits: int = 0
    branches_covered: int = 0
    branches_valid: int = 0


@dataclass
class Totals:
    """Covered and valid lines and branches of a group of files."""

    lines_covered: int = 0
    lines_valid: int = 0
    branches_covered: int = 0
    branches_valid: int = 0
    files: set[Path] = field(default_factory=set)


def _read_report(report: Path, lines: dict[Path, dict[int, LineHits]]) -> None:
    root = ElementTree.parse(report).getroot()
    sources = [Path(source.text.strip()) for source in root.iter("source") if source.text]
    for source_class in root.iter("class"):
        path = _resolve(source_class.get("filename", ""), sources)
        file_lines = lines.setdefault(path, {})
        for line in source_class.iter("line"):
            _merge_line(file_lines, line)


def _resolve(filename: str, sources: list[Path]) -> Path:
    for source in sources:
        candidate = source / filename
        if candidate.exists():
            return candidate.resolve()
    base = sources[0] if sources else Path.cwd()
    return (base / filename).resolve()


def _merge_line(file_lines: dict[int, LineHits], line: ElementTree.Element) -> None:
    merged = file_lines.setdefault(int(line.get("number", "0")), LineHits())
    merged.hits = max(merged.hits, int(line.get("hits", "0")))
    match = CONDITION_COVERAGE.search(line.get("condition-coverage", ""))
    if match is None:
        return
    merged.branches_covered = max(merged.branches_covered, int(match.group(1)))
    merged.branches_valid = max(merged.branches_valid, int(match.group(2)))


def _project_of(path: Path, workspace: Path, cache: dict[Path, str]) -> str:
    for directory in path.parents:
        if directory in cache:
            return cache[directory]
        if any(any(directory.glob(marker)) for marker in PROJECT_MARKERS):
            name = _relative_name(directory, workspace)
            cache[directory] = name
            return name
        if directory == workspace:
            break
    return OTHER_GROUP


def _relative_name(directory: Path, workspace: Path) -> str:
    try:
        return directory.relative_to(workspace).as_posix()
    except ValueError:
        return directory.as_posix()


def _group(lines: dict[Path, dict[int, LineHits]], workspace: Path) -> dict[str, Totals]:
    groups: dict[str, Totals] = {}
    cache: dict[Path, str] = {}
    for path, file_lines in lines.items():
        totals = groups.setdefault(_project_of(path, workspace, cache), Totals())
        totals.files.add(path)
        _add(totals, file_lines.values())
    return groups


def _add(totals: Totals, file_lines: Iterable[LineHits]) -> None:
    for line in file_lines:
        totals.lines_valid += 1
        totals.lines_covered += 1 if line.hits > 0 else 0
        totals.branches_valid += line.branches_valid
        totals.branches_covered += line.branches_covered


def _percent(covered: int, valid: int) -> str:
    return "–" if valid == 0 else f"{100 * covered / valid:.1f} %"


def _row(name: str, totals: Totals) -> str:
    return (
        f"| {name} | {len(totals.files)} "
        f"| {totals.lines_covered}/{totals.lines_valid} | {_percent(totals.lines_covered, totals.lines_valid)} "
        f"| {totals.branches_covered}/{totals.branches_valid} | {_percent(totals.branches_covered, totals.branches_valid)} |"
    )


def _markdown(title: str, groups: dict[str, Totals]) -> str:
    overall = Totals()
    for totals in groups.values():
        overall.lines_covered += totals.lines_covered
        overall.lines_valid += totals.lines_valid
        overall.branches_covered += totals.branches_covered
        overall.branches_valid += totals.branches_valid
        overall.files |= totals.files
    rows = [_row(f"`{name}`", groups[name]) for name in sorted(groups)]
    return "\n".join(
        [
            f"### Coverage: {title}",
            "",
            "| Project | Files | Lines | Line coverage | Branches | Branch coverage |",
            "|---|---:|---:|---:|---:|---:|",
            *rows,
            _row("**Total**", overall),
            "",
        ]
    )


def main(arguments: list[str]) -> int:
    """Merges the given reports and writes their summary.

    :param arguments: The title of the summary, followed by the report paths.
    :returns: The process exit code: 0 on success, 2 on wrong usage or no report.
    """
    if len(arguments) < 2:
        print(__doc__, file=sys.stderr)
        return 2
    title, reports = arguments[0], [Path(report) for report in arguments[1:]]
    existing = [report for report in reports if report.is_file()]
    if not existing:
        print(f"No coverage report found for {title}.", file=sys.stderr)
        return 2
    lines: dict[Path, dict[int, LineHits]] = {}
    for report in existing:
        _read_report(report, lines)
    summary = _markdown(title, _group(lines, Path.cwd().resolve()))
    step_summary = os.environ.get("GITHUB_STEP_SUMMARY")
    if step_summary:
        with open(step_summary, "a", encoding="utf-8") as output:
            output.write(summary + "\n")
    print(summary)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
