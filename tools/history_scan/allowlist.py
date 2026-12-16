"""The reviewed list of findings that are known to be made up.

Why this exists: Tests hold made-up keys and paths, and a scan that fails on them would be ignored. Each allowed
finding is listed with its reason, so that a reviewer sees every one.
When to use: Import ``load_allowlist`` from the scan.
What to expect: One entry per line of ``allowed.tsv``: ``kind``, a tab, a path glob, a tab and the reason, and
optionally a tab and the commits the entry is limited to.
"""

from __future__ import annotations

import fnmatch
import re
from dataclasses import dataclass
from pathlib import Path
from typing import Final

DEFAULT_ALLOWLIST: Final[Path] = Path(__file__).resolve().parent / "allowed.tsv"
COMMIT_PREFIX: Final[re.Pattern[str]] = re.compile(r"[0-9a-f]{7,40}")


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
    # The commit id prefixes the entry is limited to. Empty allows the kind in the path in every commit.
    commits: tuple[str, ...] = ()

    def allows(self, kind: str, path: str, commit: str) -> bool:
        """True when the finding's kind equals the entry's, its path matches the glob and, when the entry names
        commits, the finding's commit starts with one of them."""
        return (
            kind == self.kind
            and fnmatch.fnmatchcase(path, self.glob)
            and (not self.commits or commit.startswith(self.commits))
        )


def parse_allowlist(text: str) -> list[AllowEntry]:
    """
    Why this exists:
        Read the allowlist's text.
    When to use:
        On the file's content.
    What to expect:
        The entries in file order. Blank lines and lines that start with ``#`` are skipped. An optional fourth
        field lists commit ids, or prefixes of at least seven characters, separated by commas, so that an
        allowance for an old finding does not also hide a new one in the same file. ``AllowlistError`` for an
        entry that is not three or four tab separated fields, has an empty reason or names a commit that is not
        a lowercase hexadecimal id.
    """
    entries: list[AllowEntry] = []
    for number, line in enumerate(text.splitlines(), start=1):
        if not line.strip() or line.lstrip().startswith("#"):
            continue
        fields = line.split("\t")
        if len(fields) not in (3, 4) or not fields[0].strip() or not fields[1].strip():
            raise AllowlistError(number, "must hold a kind, a path glob and a reason separated by tabs")
        if not fields[2].strip():
            raise AllowlistError(number, "has no reason")
        commits = tuple(item.strip() for item in fields[3].split(",")) if len(fields) == 4 else ()
        if any(not COMMIT_PREFIX.fullmatch(commit) for commit in commits):
            raise AllowlistError(number, "names a commit that is not a lowercase hexadecimal id of 7 to 40 characters")
        entries.append(AllowEntry(fields[0].strip(), fields[1].strip(), fields[2].strip(), number, commits))
    return entries


def load_allowlist(file: Path = DEFAULT_ALLOWLIST) -> list[AllowEntry]:
    """Read the allowlist file, or return no entries when it does not exist."""
    if not file.is_file():
        return []
    return parse_allowlist(file.read_text(encoding="utf-8"))
