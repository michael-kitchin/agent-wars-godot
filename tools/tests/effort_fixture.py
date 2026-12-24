"""Builds made-up transcripts, pull request data and category files for the effort numbers tests."""

from __future__ import annotations

import csv
import io
import json
import tempfile
import unittest
from contextlib import redirect_stderr, redirect_stdout
from datetime import datetime, timedelta, timezone
from pathlib import Path

from tools.effort_stats.__main__ import main

BASE = datetime(2026, 1, 1, tzinfo=timezone.utc)
SENTINEL = "SENTINEL-MESSAGE-TEXT"


def iso(hours: float) -> str:
    """Writes the moment that many hours after the base time."""
    return (BASE + timedelta(hours=hours)).strftime("%Y-%m-%dT%H:%M:%SZ")


def call(hours: float, branch: str, message_id: str, request_id: str, model: str = "model-a", tokens=(1, 2, 3, 4)) -> dict:
    """A transcript line that is a model call."""
    usage = {
        "input_tokens": tokens[0], "output_tokens": tokens[1],
        "cache_creation_input_tokens": tokens[2], "cache_read_input_tokens": tokens[3],
        "cache_creation": {"ephemeral_5m_input_tokens": tokens[2]},
        "iterations": [{"input_tokens": tokens[0], "output_tokens": tokens[1]}],
    }
    return {
        "type": "assistant", "timestamp": iso(hours), "gitBranch": branch, "requestId": request_id,
        "cwd": SENTINEL, "message": {"id": message_id, "model": model, "usage": usage, "content": SENTINEL},
    }


def note(hours: float, branch: str) -> dict:
    """A transcript line that is not a model call."""
    return {"type": "user", "timestamp": iso(hours), "gitBranch": branch, "message": {"content": SENTINEL}}


def pull_request(number: int, branch: str, commit_hours: list[float], merged_hours: float) -> dict:
    """One ``gh pr view`` result."""
    return {
        "number": number, "title": SENTINEL, "headRefName": branch, "mergedAt": iso(merged_hours),
        "commits": [{"authoredDate": iso(hours)} for hours in commit_hours],
    }


class EffortCase(unittest.TestCase):
    """Base class: a temporary folder, a way to write inputs and a way to run the tool."""

    def setUp(self) -> None:
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.port = self.root / "port" / "nested"
        self.reference = self.root / "reference"
        self.port.mkdir(parents=True)
        self.reference.mkdir()
        self.output = self.root / "out"

    def write_lines(self, folder: Path, name: str, lines: list[dict]) -> None:
        """Writes a transcript file, with one bad line to prove that it is skipped."""
        with (folder / name).open("w", encoding="utf-8") as handle:
            handle.write("not json at all\n")
            for line in lines:
                handle.write(json.dumps(line) + "\n")

    def categories(self, rows: list[tuple[str, str, str, str, str]]) -> Path:
        """Writes a category file from branch, aliases, label, stage and domain."""
        path = self.root / "categories.csv"
        with path.open("w", encoding="utf-8", newline="") as handle:
            writer = csv.writer(handle, lineterminator="\n")
            writer.writerow(["branch", "aliases", "label", "title", "stage", "domain"])
            for branch, aliases, label, stage, domain in rows:
                writer.writerow([branch, aliases, label, f"Title {label}", stage, domain])
        return path

    def run_tool(self, prs: list[dict], categories: Path, extra: list[str] | None = None, reference: bool = False) -> tuple[int, str, str]:
        """Runs the tool and returns the exit code, standard output and standard error."""
        prs_file = self.root / "prs.json"
        prs_file.write_text(json.dumps(prs), encoding="utf-8-sig")
        argv = ["--prs", str(prs_file), "--transcripts", str(self.port.parent), "--categories", str(categories), "--output", str(self.output)]
        if reference:
            argv += ["--reference-transcripts", str(self.reference)]
        out, err = io.StringIO(), io.StringIO()
        with redirect_stdout(out), redirect_stderr(err):
            code = main(argv + (extra or []))
        return code, out.getvalue(), err.getvalue()

    def table(self, name: str) -> list[dict[str, str]]:
        """Reads one output file as rows."""
        with (self.output / name).open("r", encoding="utf-8", newline="") as handle:
            return list(csv.DictReader(handle))

    def summary(self) -> dict[str, str]:
        """Reads the summary file as a dictionary."""
        return {row["name"]: row["value"] for row in self.table("effort-summary.csv")}
