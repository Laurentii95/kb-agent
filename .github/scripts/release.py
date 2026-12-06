"""Prepares the files of a release commit and reads its release notes.

Usage:
  release.py check <version>            fails unless <version> is X.Y.Z and greater than the last release tag
  release.py prepare <version> <date>   updates the version files, adds the version's section to CHANGELOG.md and stages them
  release.py notes <version>            prints the version's section of CHANGELOG.md

The changelog section lists the commits since the last release tag that matter
to installers and integrators: breaking changes, features and fixes. Paths are
relative to the repository root, which must be the current directory.
"""

import json
import re
import subprocess
import sys
from pathlib import Path

VERSION = re.compile(r"^(\d+)\.(\d+)\.(\d+)$")
DATE = re.compile(r"^\d{4}-\d{2}-\d{2}$")
TAG = re.compile(r"^v(\d+)\.(\d+)\.(\d+)$")
COMMIT_SUBJECT = re.compile(r"^(?P<type>[a-z]+)(?P<breaking>!)?: (?P<description>.+)$")
MSBUILD_VERSION = re.compile(r"<Version>[^<]*</Version>")

BACKEND_PROPS = Path("Backend/Directory.Build.props")
PACKAGE_JSON = Path("Frontend/package.json")
PACKAGE_LOCK = Path("Frontend/package-lock.json")
CHANGELOG = Path("CHANGELOG.md")
CHANGELOG_TITLE = "# Changelog\n"
RELEASE_FILES = (CHANGELOG, BACKEND_PROPS, PACKAGE_JSON, PACKAGE_LOCK)

BREAKING_SECTION = "Breaking changes"
SECTIONS_BY_TYPE = {"feat": "Features", "fix": "Fixes"}
NO_CHANGES = "No breaking changes, features or fixes."


def _parse_version(version: str) -> tuple[int, int, int]:
    match = VERSION.match(version)
    if not match:
        sys.exit(f"Invalid version '{version}': expected X.Y.Z")
    major, minor, patch = (int(part) for part in match.groups())
    return major, minor, patch


def _git(*args: str) -> str:
    return subprocess.run(["git", *args], check=True, capture_output=True, text=True).stdout


def _last_tag() -> str | None:
    tags = [tag for tag in _git("tag", "--list", "v*").split() if TAG.match(tag)]
    return max(tags, key=lambda tag: _parse_version(tag[1:]), default=None)


def _check(version: str) -> None:
    requested = _parse_version(version)
    last = _last_tag()
    if last and requested <= _parse_version(last[1:]):
        sys.exit(f"Version {version} is not greater than the last release tag {last}")
    print(f"Version {version} is greater than the last release tag {last or '(none)'}")


def _write_json(path: Path, data: dict[str, object]) -> None:
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False, separators=(",", ": ")) + "\n", encoding="utf-8")


def _update_backend_version(version: str) -> None:
    content = BACKEND_PROPS.read_text(encoding="utf-8")
    updated, count = MSBUILD_VERSION.subn(f"<Version>{version}</Version>", content)
    if count != 1:
        sys.exit(f"Expected exactly one <Version> in {BACKEND_PROPS}, found {count}")
    BACKEND_PROPS.write_text(updated, encoding="utf-8")


def _update_package_json(version: str, release_date: str) -> None:
    package = json.loads(PACKAGE_JSON.read_text(encoding="utf-8"))
    updated: dict[str, object] = {}
    for key, value in package.items():
        if key == "releaseDate":
            continue
        updated[key] = version if key == "version" else value
        if key == "version":
            updated["releaseDate"] = release_date
    _write_json(PACKAGE_JSON, updated)


def _update_package_lock(version: str) -> None:
    lock = json.loads(PACKAGE_LOCK.read_text(encoding="utf-8"))
    lock["version"] = version
    lock["packages"][""]["version"] = version
    _write_json(PACKAGE_LOCK, lock)


def _changelog_entries() -> dict[str, list[str]]:
    last = _last_tag()
    revisions = f"{last}..HEAD" if last else "HEAD"
    subjects = _git("log", "--reverse", "--format=%s", revisions).splitlines()
    entries: dict[str, list[str]] = {BREAKING_SECTION: [], **{section: [] for section in SECTIONS_BY_TYPE.values()}}
    for subject in subjects:
        match = COMMIT_SUBJECT.match(subject)
        if not match:
            continue
        if match["breaking"]:
            entries[BREAKING_SECTION].append(match["description"])
        elif match["type"] in SECTIONS_BY_TYPE:
            entries[SECTIONS_BY_TYPE[match["type"]]].append(match["description"])
    return entries


def _changelog_section(version: str, release_date: str) -> str:
    lines = [f"## {version} ({release_date})", ""]
    for section, descriptions in _changelog_entries().items():
        if descriptions:
            lines += [f"### {section}", *(f"- {description}" for description in descriptions), ""]
    if len(lines) == 2:
        lines += [NO_CHANGES, ""]
    return "\n".join(lines)


def _update_changelog(version: str, release_date: str) -> None:
    existing = CHANGELOG.read_text(encoding="utf-8") if CHANGELOG.exists() else CHANGELOG_TITLE
    previous = existing.removeprefix(CHANGELOG_TITLE).lstrip("\n")
    CHANGELOG.write_text(f"{CHANGELOG_TITLE}\n{_changelog_section(version, release_date)}\n{previous}", encoding="utf-8")


def _prepare(version: str, release_date: str) -> None:
    _check(version)
    if not DATE.match(release_date):
        sys.exit(f"Invalid date '{release_date}': expected YYYY-MM-DD")
    _update_changelog(version, release_date)
    _update_backend_version(version)
    _update_package_json(version, release_date)
    _update_package_lock(version)
    _git("add", "--", *(str(path) for path in RELEASE_FILES))


def _notes(version: str) -> None:
    _parse_version(version)
    heading = f"## {version} ("
    section: list[str] = []
    for line in CHANGELOG.read_text(encoding="utf-8").splitlines():
        if line.startswith("## "):
            if section:
                break
            if line.startswith(heading):
                section.append(line)
        elif section:
            section.append(line)
    if not section:
        sys.exit(f"No section for version {version} in {CHANGELOG}")
    print("\n".join(section[1:]).strip())


def main(args: list[str]) -> None:
    match args:
        case ["check", version]:
            _check(version)
        case ["prepare", version, release_date]:
            _prepare(version, release_date)
        case ["notes", version]:
            _notes(version)
        case _:
            sys.exit(__doc__)


if __name__ == "__main__":
    main(sys.argv[1:])
