"""Scan every commit reachable from any ref for what must not become public.

Why this exists: The repository is published with its whole history, so a key, a private file or a person's data in any
old commit would become public too.
When to use: Call ``scan_repository`` from the command line or from a test.
What to expect: Findings by commit, path and kind. A finding never carries the matched text, and a path that is
itself the finding is withheld and replaced by the blob's short id.
"""

from __future__ import annotations

import fnmatch
from collections import Counter
from dataclasses import dataclass, field
from pathlib import Path
from typing import Final

from tools.history_scan import git_objects
from tools.history_scan.allowlist import AllowEntry
from tools.history_scan.kinds import (
    CONTENT_KINDS,
    PATH_KINDS,
    UNATTRIBUTED_KIND,
    ContentKind,
)

MAX_READ_BYTES: Final[int] = 5 * 1024 * 1024
NUL_SNIFF_BYTES: Final[int] = 8 * 1024
MESSAGE_PATH: Final[str] = "(commit message)"
TAG_MESSAGE_PATH: Final[str] = "(tag message)"
# Packs, pictures and fonts are binary by their nature, so they are counted as not read without being fetched.
BINARY_SUFFIXES: Final[tuple[str, ...]] = (
    ".zip", ".webp", ".png", ".jpg", ".jpeg", ".gif", ".ico", ".ttf", ".otf", ".woff", ".woff2",
    ".gz", ".7z", ".exe", ".dll", ".pck", ".wav", ".ogg", ".mp3", ".mp4", ".pdf",
)
ID_DISPLAY_LENGTH: Final[int] = 12


@dataclass(frozen=True)
class Finding:
    """One thing found. ``path`` is the real path for the allowlist, ``shown`` is what may be printed."""

    commit: str
    path: str
    shown: str
    kind: str


@dataclass
class ScanResult:
    """The outcome of a scan."""

    findings: list[Finding] = field(default_factory=list)
    allowed: list[Finding] = field(default_factory=list)
    stale: list[AllowEntry] = field(default_factory=list)
    commits: int = 0
    blobs_read: int = 0
    blobs_not_read: int = 0
    personal_checked: bool = False

    def counts_by_kind(self) -> Counter[str]:
        """The number of unallowed findings of each kind."""
        return Counter(finding.kind for finding in self.findings)


def _matches_text(kinds: list[ContentKind], data: bytes) -> list[str]:
    """The names of the kinds whose pattern is found in the data, each once."""
    return sorted({kind.name for kind in kinds if kind.pattern.search(data)})


def _show_path(path: str, blob_id: str, kinds: list[ContentKind]) -> str:
    """The path, or a notice in its place when a content kind or a personal pattern matches the path itself."""
    if _matches_text(kinds, path.encode("utf-8", errors="replace")):
        return f"(path withheld, blob {blob_id[:ID_DISPLAY_LENGTH]})"
    return path


def _is_binary(data: bytes) -> bool:
    return b"\0" in data[:NUL_SNIFF_BYTES]


def scan_repository(repo: Path, personal: list[ContentKind], allowlist: list[AllowEntry]) -> ScanResult:
    """
    Why this exists:
        The whole scan, apart from reading the command line.
    When to use:
        With the repository, the personal patterns (possibly none) and the allowlist.
    What to expect:
        A ``ScanResult``. Commit and annotated tag messages are read. The stash is not read, author and committer fields are not read, and no text matched
        is kept.
    """
    content_kinds = [*CONTENT_KINDS, *personal]
    result = ScanResult(personal_checked=bool(personal))
    found: dict[tuple[str, str, str], Finding] = {}

    def add(commit: str, path: str, shown: str, kind: str) -> None:
        found.setdefault((commit, path, kind), Finding(commit, path, shown, kind))

    history = git_objects.list_history(repo)
    result.commits = len(history.commits)
    for path, (commit, blob_id) in history.paths.items():
        shown = _show_path(path, blob_id, content_kinds)
        for path_kind in PATH_KINDS:
            if path_kind.pattern.search(path):
                add(commit, path, shown, path_kind.name)
        for name in _matches_text(content_kinds, path.encode("utf-8", errors="replace")):
            add(commit, path, shown, name)

    sizes = git_objects.all_blobs(repo)
    to_read: list[tuple[str, int]] = []
    for blob_id, (commit, path) in history.blobs.items():
        size = sizes.get(blob_id)
        if size is None or size > MAX_READ_BYTES or path.lower().endswith(BINARY_SUFFIXES):
            result.blobs_not_read += 1
        else:
            to_read.append((blob_id, size))
    for blob_id, content in git_objects.read_blobs(repo, to_read):
        commit, path = history.blobs[blob_id]
        if _is_binary(content):
            result.blobs_not_read += 1
            continue
        result.blobs_read += 1
        shown = _show_path(path, blob_id, content_kinds)
        for name in _matches_text(content_kinds, content):
            add(commit, path, shown, name)

    for commit, message in git_objects.commit_messages(repo):
        for name in _matches_text(content_kinds, message):
            add(commit, MESSAGE_PATH, MESSAGE_PATH, name)

    # The finding's commit is the tag object's id, which the report prints like a commit's.
    for tag_id, message in git_objects.tag_messages(repo):
        for name in _matches_text(content_kinds, message):
            add(tag_id, TAG_MESSAGE_PATH, TAG_MESSAGE_PATH, name)

    for blob_id in sorted(set(sizes) - set(history.blobs)):
        shown = f"(blob {blob_id[:ID_DISPLAY_LENGTH]})"
        add("(no commit)", shown, shown, UNATTRIBUTED_KIND)

    _apply_allowlist(list(found.values()), allowlist, result)
    result.findings.sort(key=lambda finding: (finding.commit, finding.shown, finding.kind))
    result.allowed.sort(key=lambda finding: (finding.commit, finding.shown, finding.kind))
    return result


def _apply_allowlist(findings: list[Finding], allowlist: list[AllowEntry], result: ScanResult) -> None:
    """Split the findings into unallowed and allowed, and list the entries that matched nothing."""
    used: set[int] = set()
    for finding in findings:
        match = next((entry for entry in allowlist if entry.allows(finding.kind, finding.path, finding.commit)), None)
        if match is None:
            result.findings.append(finding)
        else:
            result.allowed.append(finding)
            used.add(match.line_number)
    result.stale = [entry for entry in allowlist if entry.line_number not in used]


def format_report(result: ScanResult) -> list[str]:
    """
    Why this exists:
        The text that the command prints, which must hold no matched text.
    When to use:
        After a scan.
    What to expect:
        One line per finding, ``<commit 12>`` tab ``<path>`` tab ``<kind>``, then stale allowances and a summary.
    """
    lines = [
        f"{finding.commit[:ID_DISPLAY_LENGTH]}\t{finding.shown}\t{finding.kind}" for finding in result.findings
    ]
    for entry in result.stale:
        lines.append(f"stale-allowance: line {entry.line_number} ({entry.kind}) matched nothing")
    if not result.personal_checked:
        lines.append("Personal data was not checked: no personal patterns file was given.")
    counts = result.counts_by_kind()
    lines.append(
        f"Summary: {len(result.findings)} findings in {result.commits} commits; "
        f"{result.blobs_read} blobs read, {result.blobs_not_read} not read; "
        f"{len(result.allowed)} allowed; {len(result.stale)} stale allowances."
    )
    lines.extend(f"  {kind}: {count}" for kind, count in sorted(counts.items()))
    return lines


def path_matches(glob: str, path: str) -> bool:
    """True when the path matches the glob by ``fnmatch`` rules, case sensitive."""
    return fnmatch.fnmatchcase(path, glob)
