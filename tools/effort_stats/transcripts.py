"""Reads Claude Code transcripts into per-branch sums and moments, keeping no text.

Purpose: Streams every ``.jsonl`` file under a folder, line by line, and keeps only token sums by branch and model, and the moments of entries by branch.
When to use: Call ``scan_folder`` once for each transcript folder, with one shared ``Scan``.
Expected outcome: The ``Scan`` holds numbers only. A line that is not JSON, or has no time, is skipped.
Exceptions: ``EffortError`` when a folder cannot be read, without its path.
"""

from __future__ import annotations

import json
from collections import defaultdict
from dataclasses import dataclass, field
from pathlib import Path
from typing import Iterator

from tools.effort_stats.errors import EffortError
from tools.effort_stats.timing import parse_utc
from tools.effort_stats.usage import Usage, read_tokens

UNATTRIBUTED_BRANCHES = frozenset({"", "main", "master", "HEAD"})
"""Branch names of coordination work that no milestone owns."""


@dataclass
class Scan:
    """Purpose: Holds what the transcripts say, as numbers. When to use: Pass one to every ``scan_folder`` call. Expected outcome: Calls are deduplicated on message and request, across folders."""

    usage: dict[str, dict[str, Usage]] = field(default_factory=lambda: defaultdict(lambda: defaultdict(Usage)))
    moments: dict[str, list[int]] = field(default_factory=lambda: defaultdict(list))
    seen: set[tuple[str, str]] = field(default_factory=set)
    after_cutoff: Usage = field(default_factory=Usage)


def folder_lines(folder: Path) -> Iterator[str]:
    """Yields every line of every ``.jsonl`` file under the folder, in a fixed order, one at a time."""
    if not folder.is_dir():
        raise EffortError("A transcript folder is missing or is not a folder.")
    for file in sorted(folder.rglob("*.jsonl")):
        try:
            with file.open("r", encoding="utf-8", errors="replace") as handle:
                yield from handle
        except OSError as error:
            raise EffortError("A transcript file could not be read.") from error


def read_entry(line: str) -> tuple[int, str, dict | None, str] | None:
    """Returns the moment, the branch, the usage and the model of a line, or None when the line has no moment."""
    try:
        entry = json.loads(line)
        stamp = entry["timestamp"]
        moment = parse_utc(stamp)
    except (ValueError, KeyError, TypeError):
        return None
    if not isinstance(entry, dict):
        return None
    branch = entry.get("gitBranch")
    branch = branch if isinstance(branch, str) else ""
    message = entry.get("message")
    usage = message.get("usage") if isinstance(message, dict) else None
    if not isinstance(usage, dict):
        return moment, branch, None, ""
    model = message.get("model")
    key = (str(message.get("id") or ""), str(entry.get("requestId") or ""))
    entry_model = model if isinstance(model, str) else ""
    return moment, branch, {"usage": usage, "key": key}, entry_model


def scan_folder(scan: Scan, folder: Path, not_before: int, not_after: int, branch: str | None = None) -> None:
    """Adds the folder's calls and moments to the scan.

    Only moments from ``not_before`` to ``not_after`` count. A call after ``not_after`` is counted in ``scan.after_cutoff``.
    With ``branch`` set, every entry counts for that branch name, whatever it says.
    """
    for line in folder_lines(folder):
        entry = read_entry(line)
        if entry is None:
            continue
        moment, entry_branch, call, model = entry
        if moment < not_before:
            continue
        if moment > not_after:
            if call is not None and _is_new(scan, call["key"]):
                scan.after_cutoff.add_call(read_tokens(call["usage"]))
            continue
        name = branch if branch is not None else entry_branch
        scan.moments[name].append(moment)
        if call is not None and _is_new(scan, call["key"]):
            scan.usage[name][model].add_call(read_tokens(call["usage"]))


def _is_new(scan: Scan, key: tuple[str, str]) -> bool:
    """Says whether the call has not been seen. A call with no message id and no request id is never a repeat."""
    if key == ("", ""):
        return True
    if key in scan.seen:
        return False
    scan.seen.add(key)
    return True
