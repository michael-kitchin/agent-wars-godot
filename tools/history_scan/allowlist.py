"""The reviewed list of findings that are known to be made up.

Why this exists: Tests hold made-up keys and paths, and a scan that fails on them would be ignored. Each allowed
finding is listed with its reason, so that a reviewer sees every one.
When to use: Import ``load_allowlist`` from the scan.
What to expect: One entry per line of ``allowed.tsv``: ``kind``, a tab, a path glob, a tab and the reason.
"""

from __future__ import annotations

import fnmatch
from dataclasses import dataclass
from pathlib import Path
from typing import Final

DEFAULT_ALLOWLIST: Final[Path] = Path(__file__).resolve().parent / "allowed.tsv"


class AllowlistError(ValueError):
    """An entry has no reason or is not in the format. It carries the line number."""

    def __init__(self, line_number: int, problem: str) -> None:
        super().__init__(f"Line {line_number} of the allowlist {problem}.")
        self.line_number = line_number


@dataclass(frozen=True)
class AllowEntry:
    """One reviewed exception."""

    kind: str
    glob: str
    reason: str
    line_number: int

    def allows(self, kind: str, path: str) -> bool:
        """True when the finding's kind equals the entry's and its path matches the glob."""
        return kind == self.kind and fnmatch.fnmatchcase(path, self.glob)


def parse_allowlist(text: str) -> list[AllowEntry]:
    """
    Why this exists:
        Read the allowlist's text.
    When to use:
        On the file's content.
    What to expect:
        The entries in file order. Blank lines and lines that start with ``#`` are skipped. ``AllowlistError``
        for an entry that is not three tab separated fields or has an empty reason.
    """
    entries: list[AllowEntry] = []
    for number, line in enumerate(text.splitlines(), start=1):
        if not line.strip() or line.lstrip().startswith("#"):
            continue
        fields = line.split("\t")
        if len(fields) != 3 or not fields[0].strip() or not fields[1].strip():
            raise AllowlistError(number, "must hold a kind, a path glob and a reason separated by tabs")
        if not fields[2].strip():
            raise AllowlistError(number, "has no reason")
        entries.append(AllowEntry(fields[0].strip(), fields[1].strip(), fields[2].strip(), number))
    return entries


def load_allowlist(file: Path = DEFAULT_ALLOWLIST) -> list[AllowEntry]:
    """Read the allowlist file, or return no entries when it does not exist."""
    if not file.is_file():
        return []
    return parse_allowlist(file.read_text(encoding="utf-8"))
