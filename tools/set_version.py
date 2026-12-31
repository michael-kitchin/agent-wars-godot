"""Set the game's version in every file that holds it, or print the version that the files hold.

Run it as ``python -m tools.set_version 0.1.0-preview.2`` to set the version, or ``python -m tools.set_version --show``
to print it. The version names the downloads, the release tag (``v`` and the version) and the release notes file
(``doc/release-notes/v<version>.md``), and a sign-in compares it, so every place below must hold the same one.
It uses only the standard library. ``doc/releasing.md`` says where this step sits in a release.
"""

from __future__ import annotations

import argparse
import codecs
import re
import sys
from collections.abc import Callable
from dataclasses import dataclass
from pathlib import Path
from typing import Final

from tools.repo_paths import REPOSITORY_ROOT

# Semantic versioning 2.0 without build metadata: .NET adds "+<commit>" to the informational version itself.
VERSION_PATTERN: Final[re.Pattern[str]] = re.compile(
    r"^(?P<major>0|[1-9]\d*)\.(?P<minor>0|[1-9]\d*)\.(?P<patch>0|[1-9]\d*)"
    r"(?:-(?P<prerelease>(?:0|[1-9]\d*|\d*[A-Za-z-][0-9A-Za-z-]*)(?:\.(?:0|[1-9]\d*|\d*[A-Za-z-][0-9A-Za-z-]*))*))?$"
)
# A Windows file version is four numbers of 16 bits each.
WINDOWS_PART_LIMIT: Final[int] = 65535
PROJECT_FILE: Final[str] = "AgentWars.Godot/project.godot"
NOTES_FOLDER: Final[str] = "doc/release-notes"


class VersionError(ValueError):
    """A version that cannot be used, or a file whose version line cannot be found exactly once."""


@dataclass(frozen=True)
class Version:
    """
    Why this exists:
        The places below need the whole version or only its numbers.
    When to use:
        Made by ``parse_version``.
    What to expect:
        ``text`` is the version as given, and ``numbers`` its major, minor and patch numbers.
    """

    text: str
    numbers: tuple[int, int, int]


@dataclass(frozen=True)
class VersionPlace:
    """
    Why this exists:
        Names one line that holds the version, so that one list says where the version lives.
    When to use:
        In ``PLACES``.
    What to expect:
        ``pattern`` has three groups: the text before the value, the value and the text after it. It must match
        exactly once in the file at ``path``, a path relative to the repository root with ``/`` between folders.
        ``form`` turns the version into the value that the line takes.
    """

    path: str
    pattern: re.Pattern[str]
    form: Callable[[Version], str]


def _whole(version: Version) -> str:
    """The version as given, such as ``0.1.0-preview.2``."""
    return version.text


def _three_numbers(version: Version) -> str:
    """The numbers alone, such as ``0.1.0``, which macOS takes as the bundle version."""
    return ".".join(str(number) for number in version.numbers)


def _four_numbers(version: Version) -> str:
    """The numbers and a zero, such as ``0.1.0.0``, which Windows takes as the file and product version."""
    return _three_numbers(version) + ".0"


def _preset_line(key: str) -> re.Pattern[str]:
    """The line of an export preset option whose value is a quoted string."""
    return re.compile(rf'^(application/{re.escape(key)}=")([^"]*)(")', re.MULTILINE)


_CSPROJ_VERSION: Final[re.Pattern[str]] = re.compile(r"(<Version>)([^<]*)(</Version>)")
_PRESETS: Final[str] = "AgentWars.Godot/export_presets.cfg"

PLACES: Final[tuple[VersionPlace, ...]] = (
    VersionPlace(PROJECT_FILE, re.compile(r'^(config/version=")([^"]*)(")', re.MULTILINE), _whole),
    VersionPlace("AgentWars.Godot/AgentWars.Godot.csproj", _CSPROJ_VERSION, _whole),
    VersionPlace("AgentWars.Host/AgentWars.Host.csproj", _CSPROJ_VERSION, _whole),
    VersionPlace(_PRESETS, _preset_line("file_version"), _four_numbers),
    VersionPlace(_PRESETS, _preset_line("product_version"), _four_numbers),
    VersionPlace(_PRESETS, _preset_line("short_version"), _three_numbers),
    VersionPlace(_PRESETS, _preset_line("version"), _three_numbers),
    # The issue form's example of the version, which a reporter reads from Settings, About.
    VersionPlace(
        ".github/ISSUE_TEMPLATE/bug_report.yml",
        re.compile(r'(id: version\r?\n(?:[^\n]*\n){0,6}?[ \t]*placeholder: ")([^"]*)(")'),
        _whole,
    ),
)


def parse_version(text: str) -> Version:
    """
    Why this exists:
        Refuse a version that would make a bad tag, a bad file name or a Windows file version that does not fit.
    When to use:
        Before any file is changed.
    What to expect:
        The version. ``VersionError`` for a leading ``v``, build metadata, anything that is not semantic versioning
        2.0, or a number over 65535.
    """
    if text.startswith(("v", "V")):
        raise VersionError(f"Give the version without the 'v' of the tag, such as '{text[1:]}'.")
    match = VERSION_PATTERN.match(text)
    if not match:
        raise VersionError(f"'{text}' is not a version such as 0.1.0 or 0.1.0-preview.2 (semantic versioning, no '+').")
    numbers = (int(match.group("major")), int(match.group("minor")), int(match.group("patch")))
    if any(number > WINDOWS_PART_LIMIT for number in numbers):
        raise VersionError(f"Each number of '{text}' must be at most {WINDOWS_PART_LIMIT}, which Windows allows.")
    return Version(text, numbers)


@dataclass(frozen=True)
class _TextFile:
    """A file's text with its byte order mark kept aside, so that writing it back changes only the value."""

    bom: bytes
    text: str

    @staticmethod
    def read(path: Path) -> _TextFile:
        """Reads the file as UTF-8 without changing its line endings."""
        data = path.read_bytes()
        bom = codecs.BOM_UTF8 if data.startswith(codecs.BOM_UTF8) else b""
        return _TextFile(bom, data[len(bom) :].decode("utf-8"))

    def to_bytes(self) -> bytes:
        """The bytes to write back."""
        return self.bom + self.text.encode("utf-8")


def _replace_once(text: str, place: VersionPlace, value: str) -> str:
    """The text with the place's value replaced, or ``VersionError`` when the place does not match exactly once."""
    count = len(place.pattern.findall(text))
    if count != 1:
        raise VersionError(f"{place.path}: expected one version line for {place.pattern.pattern!r}, found {count}.")
    return place.pattern.sub(lambda match: match.group(1) + value + match.group(3), text)


def plan_changes(root: Path, version: Version) -> dict[Path, bytes]:
    """
    Why this exists:
        Work out every file's new bytes before writing any, so that a missing line leaves every file as it was.
    When to use:
        Before ``write_changes``.
    What to expect:
        The new bytes of each file whose text changes, keyed by its path. A file that already holds the version is
        left out. ``VersionError`` when a place does not match exactly once, and ``OSError`` when a file is missing.
    """
    texts: dict[Path, _TextFile] = {}
    originals: dict[Path, str] = {}
    for place in PLACES:
        path = root.joinpath(*place.path.split("/"))
        if path not in texts:
            texts[path] = _TextFile.read(path)
            originals[path] = texts[path].text
        current = texts[path]
        texts[path] = _TextFile(current.bom, _replace_once(current.text, place, place.form(version)))
    return {path: file.to_bytes() for path, file in texts.items() if file.text != originals[path]}


def write_changes(changes: dict[Path, bytes]) -> None:
    """Writes each file's new bytes, which keep its line endings and its byte order mark."""
    for path, data in changes.items():
        path.write_bytes(data)


def read_version(root: Path) -> str:
    """
    Why this exists:
        The release workflow and a person need the version that the files hold now.
    When to use:
        For ``--show``.
    What to expect:
        The value of ``config/version`` in the Godot project. ``VersionError`` when it is missing or empty.
    """
    place = PLACES[0]
    match = place.pattern.search(_TextFile.read(root.joinpath(*place.path.split("/"))).text)
    if not match or not match.group(2).strip():
        raise VersionError(f"{place.path} has no config/version.")
    return match.group(2).strip()


def notes_path(root: Path, version: str) -> Path:
    """The release notes file of a version, which the draft release reads as its body."""
    return root.joinpath(*NOTES_FOLDER.split("/"), f"v{version}.md")


def build_parser() -> argparse.ArgumentParser:
    """The command line."""
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    choice = parser.add_mutually_exclusive_group(required=True)
    choice.add_argument("version", nargs="?", help="The new version, such as 0.1.0-preview.2, without the 'v'.")
    choice.add_argument("--show", action="store_true", help="Print the version that the files hold, and change nothing.")
    return parser


def main(argv: list[str] | None = None, root: Path = REPOSITORY_ROOT) -> int:
    """Set or show the version and return the exit code: 0 done, 1 a file could not be read or changed, 2 bad usage."""
    options = build_parser().parse_args(argv)
    try:
        if options.show:
            print(read_version(root))
            return 0
        version = parse_version(options.version)
    except VersionError as error:
        print(error)
        return 2 if not options.show else 1
    try:
        changes = plan_changes(root, version)
    except (VersionError, OSError) as error:
        print(f"Nothing was changed: {error}")
        return 1
    write_changes(changes)
    if changes:
        print(f"Set the version to {version.text} in {len(changes)} files:")
        for path in changes:
            print(f"- {path.relative_to(root).as_posix()}")
    else:
        print(f"Every file already holds {version.text}.")
    notes = notes_path(root, version.text)
    if not notes.is_file():
        print(f"Write the release notes next: {notes.relative_to(root).as_posix()} (see doc/releasing.md).")
    return 0


if __name__ == "__main__":
    sys.exit(main())
