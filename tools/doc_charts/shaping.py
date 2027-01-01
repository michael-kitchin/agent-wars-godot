"""Shapes the effort CSV rows into chart series, with no plotting library.

Purpose: Reads the effort files and computes shares, groups, stacks and timeline segments.
When to use: Call from ``plotting`` and from tests. Nothing here imports matplotlib.
Expected outcome: Shares of each series sum to 100, rows keep the file's order, and the unattributed row counts in the token totals only.
Exceptions: ``ChartError`` for a missing file or column, without a path.
"""

from __future__ import annotations

import csv
from dataclasses import dataclass
from datetime import datetime, timedelta, timezone
from pathlib import Path
from typing import Final

LOCAL_OFFSET_HOURS: Final[int] = -7
"""The owner's local time, UTC minus seven hours, for every time that a chart shows."""

LOCAL_LABEL: Final[str] = f"UTC{'−' if LOCAL_OFFSET_HOURS < 0 else '+'}{abs(LOCAL_OFFSET_HOURS)}"
"""The name of that offset for an axis, made from the offset so the two cannot disagree."""

UNATTRIBUTED: Final[str] = "Unattributed"
"""The label, stage and domain of calls that belong to no milestone."""

STAGE_ORDER: Final[tuple[str, ...]] = ("Groundwork", "Core port", "Client and map", "Network play", "Release", "Fixes and cleanup", "Godot 4.8 upgrade")
DOMAIN_ORDER: Final[tuple[str, ...]] = (
    "Foundation", "Core rules", "AI and messages", "Map and visuals", "Interface", "Battles", "Multiplayer", "Packaging", "Fixes",
)
KIND_COLUMNS: Final[tuple[tuple[str, str], ...]] = (
    ("cache_read_tokens", "Cache reads"), ("cache_write_tokens", "Cache writes"), ("output_tokens", "Output"), ("input_tokens", "Input"),
)


class ChartError(Exception):
    """A data file is missing or has the wrong columns."""


@dataclass(frozen=True)
class Share:
    """Purpose: One bar pair. When to use: Drawn as hours and tokens next to each other. Expected outcome: Shares are percentages of each series' own total."""

    name: str
    hours: float
    tokens: int
    hours_share: float
    token_share: float


@dataclass(frozen=True)
class Segment:
    """Purpose: One counted stretch on the timeline. When to use: Drawn in the row's lane. Expected outcome: Times are in local time."""

    label: str
    start: datetime
    end: datetime
    kind: str


def read_table(folder: Path, name: str, columns: tuple[str, ...]) -> list[dict[str, str]]:
    """Reads a CSV file and checks that it has the columns."""
    try:
        with (folder / name).open("r", encoding="utf-8", newline="") as handle:
            reader = csv.DictReader(handle)
            present = reader.fieldnames or []
            rows = list(reader)
    except (OSError, UnicodeDecodeError) as error:
        raise ChartError(f"The data file {name} could not be read.") from error
    for column in columns:
        if column not in present:
            raise ChartError(f"The data file {name} has no column {column}.")
    return rows


def to_local(utc_text: str) -> datetime:
    """Turns an ISO UTC time with a trailing ``Z`` into local time."""
    moment = datetime.strptime(utc_text, "%Y-%m-%dT%H:%M:%SZ").replace(tzinfo=timezone.utc)
    return moment.astimezone(timezone(timedelta(hours=LOCAL_OFFSET_HOURS)))


def milestone_shares(rows: list[dict[str, str]]) -> list[Share]:
    """One share for each milestone row, in the file's order, with the unattributed row last."""
    return _shares([(r["label"], float(r["hours"]), int(r["total_tokens"])) for r in rows])


def group_shares(rows: list[dict[str, str]], column: str, order: tuple[str, ...]) -> list[Share]:
    """Sums the rows by a column (stage or domain) in the given order. Unattributed tokens form a last group."""
    hours: dict[str, float] = {}
    tokens: dict[str, int] = {}
    for row in rows:
        group = row[column]
        hours[group] = hours.get(group, 0.0) + float(row["hours"])
        tokens[group] = tokens.get(group, 0) + int(row["total_tokens"])
    names = [name for name in order if name in hours]
    names += [name for name in hours if name not in order and name != UNATTRIBUTED]
    if UNATTRIBUTED in hours:
        names.append(UNATTRIBUTED)
    return _shares([(name, hours[name], tokens[name]) for name in names])


def _shares(items: list[tuple[str, float, int]]) -> list[Share]:
    """Turns hours and tokens into shares of each series' own total."""
    total_hours = sum(item[1] for item in items)
    total_tokens = sum(item[2] for item in items)
    return [
        Share(name, hours, tokens, 100 * hours / total_hours if total_hours else 0.0, 100 * tokens / total_tokens if total_tokens else 0.0)
        for name, hours, tokens in items
    ]


def kind_stacks(rows: list[dict[str, str]], order: tuple[str, ...]) -> dict[str, dict[str, int]]:
    """For each stage, the tokens of each of the four kinds."""
    stacks: dict[str, dict[str, int]] = {}
    for row in rows:
        stack = stacks.setdefault(row["stage"], {column: 0 for column, _ in KIND_COLUMNS})
        for column, _ in KIND_COLUMNS:
            stack[column] += int(row[column])
    return _ordered(stacks, order)


def model_stacks(milestones: list[dict[str, str]], models: list[dict[str, str]], order: tuple[str, ...]) -> dict[str, dict[str, int]]:
    """For each stage, the tokens of each model. A milestone's stage comes from the milestone file."""
    stage_of = {row["label"]: row["stage"] for row in milestones}
    stacks: dict[str, dict[str, int]] = {}
    for row in models:
        if row["label"] not in stage_of:
            raise ChartError(f"The model file names a milestone that the milestone file lacks: {row['label']}.")
        stack = stacks.setdefault(stage_of[row["label"]], {})
        stack[row["model"]] = stack.get(row["model"], 0) + int(row["total_tokens"])
    return _ordered(stacks, order)


def _ordered(stacks: dict[str, dict[str, int]], order: tuple[str, ...]) -> dict[str, dict[str, int]]:
    """Orders the stages and puts the unattributed one last."""
    names = [n for n in order if n in stacks] + [n for n in stacks if n not in order and n != UNATTRIBUTED]
    if UNATTRIBUTED in stacks:
        names.append(UNATTRIBUTED)
    return {name: stacks[name] for name in names}


def timeline_segments(activity: list[dict[str, str]]) -> list[Segment]:
    """Turns the activity rows into segments in local time, in the file's order."""
    return [Segment(r["label"], to_local(r["start_utc"]), to_local(r["end_utc"]), r["kind"]) for r in activity]


def summary_values(rows: list[dict[str, str]]) -> dict[str, str]:
    """The summary file as a dictionary."""
    return {row["name"]: row["value"] for row in rows}
