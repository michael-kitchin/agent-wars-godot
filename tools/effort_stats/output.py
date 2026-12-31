"""Writes the four CSV files of the effort numbers.

Purpose: Formats the report as numbers and times only, with ``.`` decimals, UTC times with ``Z`` and ``\\n`` line endings.
When to use: Call ``write_all`` once, with a folder that exists or can be made.
Expected outcome: ``effort-by-milestone.csv``, ``effort-by-model.csv``, ``effort-activity.csv`` and ``effort-summary.csv`` in the folder.
Exceptions: ``EffortError`` when a file cannot be written, without its path.
"""

from __future__ import annotations

import csv
from pathlib import Path
from typing import Iterable

from tools.effort_stats.errors import EffortError
from tools.effort_stats.rows import Milestone, Report
from tools.effort_stats.timing import IDLE_GAP_HOURS, MS_PER_HOUR, format_utc
from tools.effort_stats.usage import SYNTHETIC_MODEL

MILESTONE_COLUMNS = (
    "label,title,stage,domain,pr,first_commit_utc,merged_utc,planning_start_utc,planning_span_hours,build_span_hours,"
    "planning_hours,build_hours,hours,calls,input_tokens,output_tokens,cache_write_tokens,cache_read_tokens,total_tokens"
).split(",")
MODEL_COLUMNS = "label,model,calls,input_tokens,output_tokens,cache_write_tokens,cache_read_tokens,total_tokens".split(",")
ACTIVITY_COLUMNS = "label,start_utc,end_utc,kind".split(",")


def hours(milliseconds: int) -> str:
    """Writes milliseconds as hours with two decimals."""
    return f"{milliseconds / MS_PER_HOUR:.2f}"


def stamp(moment: int | None) -> str:
    """Writes a moment as UTC, or nothing when there is none."""
    return "" if moment is None else format_utc(moment)


def write_all(report: Report, folder: Path) -> None:
    """Writes the four files into the folder."""
    try:
        folder.mkdir(parents=True, exist_ok=True)
    except OSError as error:
        raise EffortError("The output folder could not be made.") from error
    _write(folder / "effort-by-milestone.csv", MILESTONE_COLUMNS, _milestone_rows(report))
    _write(folder / "effort-by-model.csv", MODEL_COLUMNS, _model_rows(report))
    _write(folder / "effort-activity.csv", ACTIVITY_COLUMNS, _activity_rows(report))
    _write(folder / "effort-summary.csv", ["name", "value"], _summary_rows(report))


def _write(path: Path, columns: list[str], rows: Iterable[list[str]]) -> None:
    """Writes one CSV file with ``\\n`` line endings."""
    try:
        with path.open("w", encoding="utf-8", newline="") as handle:
            writer = csv.writer(handle, lineterminator="\n")
            writer.writerow(columns)
            writer.writerows(rows)
    except OSError as error:
        raise EffortError("An output file could not be written.") from error


def _milestone_rows(report: Report) -> Iterable[list[str]]:
    """One row for each milestone and the unattributed row."""
    for row in report.milestones:
        use = row.usage
        yield [
            row.label, row.title, row.stage, row.domain, "" if row.pr is None else str(row.pr),
            stamp(row.first_commit), stamp(row.merged), stamp(row.planning_start),
            hours(row.planning_span), hours(row.build_span), hours(row.planning), hours(row.build), hours(row.planning + row.build),
            str(use.calls), str(use.input_tokens), str(use.output_tokens), str(use.cache_write_tokens), str(use.cache_read_tokens), str(use.total),
        ]


def _model_rows(report: Report) -> Iterable[list[str]]:
    """One row for each milestone and model, with the synthetic calls left out."""
    for row in report.milestones:
        for model in sorted(row.by_model):
            if model == SYNTHETIC_MODEL or model == "":
                continue
            use = row.by_model[model]
            yield [row.label, model, str(use.calls), str(use.input_tokens), str(use.output_tokens),
                   str(use.cache_write_tokens), str(use.cache_read_tokens), str(use.total)]


def _activity_rows(report: Report) -> Iterable[list[str]]:
    """One row for each counted stretch."""
    for row in report.milestones:
        for start, end, kind in sorted(row.activity):
            yield [row.label, format_utc(start), format_utc(end), kind]


def _summary_rows(report: Report) -> list[list[str]]:
    """The totals, the calendar span and what was left out."""
    from tools.effort_stats.usage import Usage

    total = Usage()
    for row in report.milestones:
        total.add(row.usage)
    summed = sum(row.planning + row.build for row in report.milestones)
    raw = sum(row.planning_span + row.build_span for row in report.milestones)
    span = report.calendar_end - report.calendar_start
    return [
        ["summed_hours", hours(summed)],
        ["active_hours", hours(_active(report))],
        ["summed_span_hours", hours(raw)],
        ["idle_gap_hours", str(IDLE_GAP_HOURS)],
        ["calendar_start_utc", format_utc(report.calendar_start)],
        ["calendar_end_utc", format_utc(report.calendar_end)],
        ["calendar_hours", hours(span)],
        ["last_pr", "" if report.last_pr is None else str(report.last_pr)],
        ["calls", str(total.calls)],
        ["total_tokens", str(total.total)],
        ["input_tokens", str(total.input_tokens)],
        ["output_tokens", str(total.output_tokens)],
        ["cache_write_tokens", str(total.cache_write_tokens)],
        ["cache_read_tokens", str(total.cache_read_tokens)],
        ["left_out_calls", str(report.left_out.calls)],
        ["left_out_tokens", str(report.left_out.total)],
        ["after_cutoff_calls", str(report.after_cutoff.calls)],
    ]


def _active(report: Report) -> int:
    """Purpose: The wall-clock time in which at least one row was active, so parallel sessions count once. When to use: For the summary. Expected outcome: The length of the union of every row's counted stretches, which never exceeds the calendar span."""
    total = 0
    reach: int | None = None
    for start, end in sorted((start, end) for row in report.milestones for start, end, _ in row.activity):
        if reach is None or start > reach:
            total += end - start
            reach = end
        elif end > reach:
            total += end - reach
            reach = end
    return total
