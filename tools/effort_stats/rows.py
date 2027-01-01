"""Turns the scanned transcripts and the pull requests into milestone rows.

Purpose: Applies the counting method: build time, the planning allowance, the gap rule, tokens by branch, and the leave-out and unknown-branch checks.
When to use: Call ``build_report`` after ``scan_folder`` has run for every transcript folder.
Expected outcome: A ``Report`` with one ``Milestone`` for each category row and one for the unattributed calls, in merge order.
Exceptions: ``EffortError`` for a branch that nothing accounts for, a branch that two merged pull requests share, a left-out branch that has a merged pull request or a category row, or a category row with no data.
"""

from __future__ import annotations

from dataclasses import dataclass, field

from tools.effort_stats.errors import EffortError
from tools.effort_stats.inputs import REFERENCE_BRANCH, Category, PullRequest
from tools.effort_stats.timing import between, counted_ms, stretches
from tools.effort_stats.transcripts import UNATTRIBUTED_BRANCHES, Scan
from tools.effort_stats.usage import Usage

UNATTRIBUTED_LABEL = "Unattributed"
"""The label of the row for calls on main, master, HEAD or no branch."""


@dataclass
class Milestone:
    """Purpose: One row of the effort numbers. When to use: Built by ``build_report``. Expected outcome: Times are milliseconds, and ``by_model`` holds the row's tokens for each model."""

    label: str
    title: str
    stage: str
    domain: str
    pr: int | None = None
    first_commit: int | None = None
    merged: int | None = None
    planning_start: int | None = None
    planning_span: int = 0
    build_span: int = 0
    planning: int = 0
    build: int = 0
    activity: list[tuple[int, int, str]] = field(default_factory=list)
    by_model: dict[str, Usage] = field(default_factory=dict)

    @property
    def usage(self) -> Usage:
        """All of the row's tokens, over every model."""
        total = Usage()
        for part in self.by_model.values():
            total.add(part)
        return total


@dataclass
class Report:
    """Purpose: The finished numbers. When to use: Pass it to the CSV writers. Expected outcome: ``milestones`` are in order, with the reference row first and the unattributed row last."""

    milestones: list[Milestone]
    calendar_start: int
    calendar_end: int
    last_pr: int | None
    left_out: Usage
    after_cutoff: Usage


def build_report(
    prs: list[PullRequest], categories: list[Category], port: Scan, reference: Scan, left_out_branches: list[str], calendar_start: int
) -> Report:
    """Builds the report from the pull requests, the category rows and the two scans. The calendar starts at ``calendar_start``."""
    by_branch = _by_branch(prs)
    owner = {name: category for category in categories for name in category.branches}
    _check_leave_out(by_branch, owner, left_out_branches)
    calendar_end = max(pr.merged for pr in prs)
    _check_branches(port, owner, set(left_out_branches), set(by_branch))
    milestones = []
    for category in categories:
        if category.branch == REFERENCE_BRANCH:
            milestones.append(_reference_row(category, reference))
        else:
            milestones.append(_milestone(category, by_branch.get(category.branch), port))
    milestones.sort(key=_order)
    milestones.append(_unattributed_row(port))
    left_out = Usage()
    for branch in left_out_branches:
        for part in port.usage.get(branch, {}).values():
            left_out.add(part)
    numbered = [pr for pr in prs if pr.number is not None]
    last_pr = max(numbered, key=lambda pr: pr.merged).number if numbered else None
    return Report(milestones, calendar_start, calendar_end, last_pr, left_out, port.after_cutoff)


def _order(milestone: Milestone) -> tuple[int, int]:
    """Puts the reference row first and the rest by merge time."""
    return (0, 0) if milestone.merged is None else (1, milestone.merged)


def _by_branch(prs: list[PullRequest]) -> dict[str, PullRequest]:
    """Keys the pull requests by head branch, and refuses a branch that two merged pull requests share, since one row could not hold both."""
    by_branch: dict[str, PullRequest] = {}
    for pr in prs:
        if pr.branch in by_branch:
            first = by_branch[pr.branch]
            both = f"merged PRs {first.number} and {pr.number}" if None not in (first.number, pr.number) else "two entries, one of them not merged yet"
            raise EffortError(f"The branch {pr.branch} has {both}. Rename one in the file and give it its own category row.")
        by_branch[pr.branch] = pr
    return by_branch


def _check_leave_out(by_branch: dict[str, PullRequest], owner: dict[str, Category], left_out_branches: list[str]) -> None:
    """Refuses a left-out branch that has a merged pull request or that a category row counts, since its tokens would count twice."""
    for branch in left_out_branches:
        if branch in by_branch:
            number = by_branch[branch].number
            entry = "an entry that is not merged yet" if number is None else f"merged PR {number}"
            raise EffortError(f"The branch {branch} is left out but has {entry}.")
        if branch in owner:
            raise EffortError(f"The branch {branch} is left out but the category row {owner[branch].label} counts it.")


def _check_branches(port: Scan, owner: dict[str, Category], left_out: set[str], merged: set[str]) -> None:
    """Raises for a branch with calls that no row, no unattributed name and no leave-out accounts for."""
    for branch in sorted(port.usage):
        if branch in owner or branch in left_out or branch in UNATTRIBUTED_BRANCHES:
            continue
        tokens = sum(part.total for part in port.usage[branch].values())
        raise EffortError(f"The branch {branch} has {tokens} tokens that no category row, leave-out or unattributed name accounts for.")
    for branch, category in owner.items():
        if branch == category.branch and branch != REFERENCE_BRANCH and branch not in merged and branch not in port.moments:
            raise EffortError(f"The category row {category.label} has no merged PR and no transcript entries.")


def _milestone(category: Category, pr: PullRequest | None, port: Scan) -> Milestone:
    """Counts one pull request's row."""
    row = Milestone(category.label, category.title, category.stage, category.domain)
    names = category.branches
    entries = [moment for name in names for moment in port.moments.get(name, [])]
    for name in names:
        for model, part in port.usage.get(name, {}).items():
            row.by_model.setdefault(model, Usage()).add(part)
    if pr is None:
        raise EffortError(f"The category row {category.label} names a branch with no merged PR in the file.")
    row.pr, row.merged, row.first_commit = pr.number, pr.merged, min(pr.commits)
    row.build_span = row.merged - row.first_commit
    build_moments = between([*entries, *pr.commits, row.merged], row.first_commit, row.merged)
    row.build = counted_ms(build_moments)
    _add_activity(row, build_moments, "build")
    earlier = [moment for moment in entries if moment < row.first_commit]
    if earlier:
        row.planning_start = min(earlier)
        row.planning_span = row.first_commit - row.planning_start
        planning_moments = [*between(earlier, row.planning_start, row.first_commit), row.first_commit]
        row.planning = counted_ms(planning_moments)
        _add_activity(row, planning_moments, "planning")
    return row


def _reference_row(category: Category, reference: Scan) -> Milestone:
    """Counts the reference clone's row, whose time is all build time from its first to its last entry."""
    row = Milestone(category.label, category.title, category.stage, category.domain)
    moments = [moment for entries in reference.moments.values() for moment in entries]
    if not moments:
        raise EffortError(f"The category row {category.label} has no merged PR and no transcript entries.")
    for part_by_model in reference.usage.values():
        for model, part in part_by_model.items():
            row.by_model.setdefault(model, Usage()).add(part)
    row.build_span = max(moments) - min(moments)
    row.build = counted_ms(moments)
    _add_activity(row, moments, "build")
    return row


def _unattributed_row(port: Scan) -> Milestone:
    """Sums the calls on main, master, HEAD and no branch. The row has no time."""
    row = Milestone(UNATTRIBUTED_LABEL, "Calls on main and no branch", "Unattributed", "Unattributed")
    for branch in UNATTRIBUTED_BRANCHES:
        for model, part in port.usage.get(branch, {}).items():
            row.by_model.setdefault(model, Usage()).add(part)
    return row


def _add_activity(row: Milestone, moments: list[int], kind: str) -> None:
    """Records each counted stretch of the moments."""
    for start, end in stretches(moments):
        row.activity.append((start, end, kind))
