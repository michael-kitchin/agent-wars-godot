"""Command line of the effort numbers tool. Run ``python -m tools.effort_stats --help``."""

from __future__ import annotations

import argparse
import sys
from pathlib import Path

from tools.effort_stats.errors import EffortError
from tools.effort_stats.inputs import read_categories, read_prs
from tools.effort_stats.output import write_all
from tools.effort_stats.rows import build_report
from tools.effort_stats.timing import parse_utc
from tools.effort_stats.transcripts import Scan, scan_folder


def main(argv: list[str] | None = None) -> int:
    """Reads the inputs, builds the report, writes the CSV files and prints counts only."""
    parser = argparse.ArgumentParser(prog="python -m tools.effort_stats", description=__doc__)
    parser.add_argument("--prs", type=Path, required=True, help="JSON list of `gh pr view` results with commits")
    parser.add_argument("--transcripts", type=Path, action="append", required=True, help="a transcript folder of this repository, repeatable")
    parser.add_argument("--reference-transcripts", type=Path, action="append", default=[], help="a transcript folder of the reference clone, repeatable")
    parser.add_argument("--categories", type=Path, required=True, help="the effort-categories.csv file")
    parser.add_argument("--leave-out", action="append", default=[], help="a branch with no merged PR to leave out, repeatable")
    parser.add_argument("--first-commit", help="the repository's first commit time, when it came before every pull request (ISO time); default: the earliest pull request commit")
    parser.add_argument("--output", type=Path, required=True, help="the folder for the CSV files")
    args = parser.parse_args(argv)
    try:
        prs = read_prs(args.prs)
        categories = read_categories(args.categories)
        start = min(moment for pr in prs for moment in pr.commits)
        if args.first_commit:
            start = min(start, _first_commit(args.first_commit))
        cutoff = max(pr.merged for pr in prs)
        port = Scan()
        reference = Scan(seen=port.seen)
        for folder in args.transcripts:
            scan_folder(port, folder, 0, cutoff)
        for folder in args.reference_transcripts:
            scan_folder(reference, folder, start, cutoff, branch="@reference")
        report = build_report(prs, categories, port, reference, args.leave_out, start)
        write_all(report, args.output)
    except EffortError as error:
        print(f"effort_stats: {error}", file=sys.stderr)
        return 1
    print(f"{len(report.milestones)} rows, {sum(m.usage.calls for m in report.milestones)} calls, last PR {report.last_pr or 'none'}")
    print(f"left out {report.left_out.calls} calls and {report.left_out.total} tokens; {report.after_cutoff.calls} calls came after the last merge")
    return 0


def _first_commit(text: str) -> int:
    """Reads the ``--first-commit`` time, with the tool's own error for a bad one."""
    try:
        return parse_utc(text)
    except ValueError as error:
        raise EffortError("--first-commit must be an ISO time, such as 2026-12-12T00:27:55Z.") from error


if __name__ == "__main__":
    sys.exit(main())
