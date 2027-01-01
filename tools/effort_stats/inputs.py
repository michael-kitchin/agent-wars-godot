"""Reads the saved pull request data and the category file.

Purpose: Turns ``prs.json`` (one ``gh pr view`` result for each merged pull request) and ``effort-categories.csv`` into plain records.
When to use: Call ``read_prs`` and ``read_categories`` before the transcripts are scanned.
Expected outcome: Every pull request has its commits' authored times, and every category row names its branch and aliases.
Exceptions: ``EffortError`` for an empty list, a pull request with no commit or with 100 or more commits, a missing field, or a file that is not what it should be.
"""

from __future__ import annotations

import csv
import json
from dataclasses import dataclass
from pathlib import Path

from tools.effort_stats.errors import EffortError
from tools.effort_stats.timing import parse_utc

REFERENCE_BRANCH = "@reference"
"""The category branch of the reference clone's transcripts, which has no pull request."""

COMMIT_LIST_LIMIT = 100
"""``gh`` may cut a commit list off at this length, so a pull request that lists this many is refused."""


@dataclass(frozen=True)
class PullRequest:
    """Purpose: One merged pull request, or a branch not merged yet. When to use: Read from ``prs.json``. Expected outcome: Times are milliseconds since 1970 UTC.

    A branch that is not merged yet has no number, and ``merged`` is the moment where its count stops.
    """

    number: int | None
    branch: str
    merged: int
    commits: tuple[int, ...]


@dataclass(frozen=True)
class Category:
    """Purpose: One row of the category file. When to use: Read from ``effort-categories.csv``. Expected outcome: ``branches`` holds the branch and its aliases."""

    branch: str
    branches: tuple[str, ...]
    label: str
    title: str
    stage: str
    domain: str


def read_prs(path: Path) -> list[PullRequest]:
    """Reads the pull requests, with a byte order mark allowed, and refuses a commit list that may be cut off."""
    try:
        data = json.loads(path.read_text(encoding="utf-8-sig"))
    except (OSError, ValueError) as error:
        raise EffortError("The pull request file could not be read as JSON.") from error
    if not isinstance(data, list):
        raise EffortError("The pull request file must hold a list.")
    if not data:
        raise EffortError("The pull request file lists no pull request.")
    return [_read_pr(item) for item in data]


def _read_pr(item: dict) -> PullRequest:
    """Reads one pull request from its ``gh pr view`` JSON."""
    try:
        number = None if item["number"] is None else int(item["number"])
        branch = item["headRefName"]
        name = f"The branch {branch}" if number is None else f"PR {number}"
        commits = item["commits"]
        if len(commits) >= COMMIT_LIST_LIMIT:
            raise EffortError(
                f"{name} lists {len(commits)} commits, and gh may have cut the list off. Read its first commit from git and edit the file."
            )
        if not commits:
            raise EffortError(f"{name} lists no commit, so its first commit time is unknown.")
        return PullRequest(number, branch, parse_utc(item["mergedAt"]), tuple(parse_utc(c["authoredDate"]) for c in commits))
    except (KeyError, TypeError, ValueError) as error:
        raise EffortError("A pull request in the file lacks a number, branch, merge time or commit time.") from error


def read_categories(path: Path) -> list[Category]:
    """Reads the category rows and checks that each label and each branch name is used once."""
    try:
        with path.open("r", encoding="utf-8-sig", newline="") as handle:
            records = list(csv.DictReader(handle))
    except OSError as error:
        raise EffortError("The category file could not be read.") from error
    categories = []
    for record in records:
        try:
            aliases = tuple(name for name in record["aliases"].split(";") if name)
            categories.append(
                Category(record["branch"], (record["branch"], *aliases), record["label"], record["title"], record["stage"], record["domain"])
            )
        except (KeyError, AttributeError) as error:
            raise EffortError("The category file needs the columns branch, aliases, label, title, stage and domain.") from error
    _check_unique([c.label for c in categories], "label")
    _check_unique([name for c in categories for name in c.branches], "branch name")
    return categories


def _check_unique(values: list[str], what: str) -> None:
    """Raises when a value repeats."""
    seen: set[str] = set()
    for value in values:
        if value in seen:
            raise EffortError(f"The category file uses the {what} {value} twice.")
        seen.add(value)
