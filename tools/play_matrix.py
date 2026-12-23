"""Play the host over a matrix of maps and seat counts, and check that each match completes.

Run it as ``python -m tools.play_matrix ai`` or ``humans``. It builds the host once, then starts the
built program for each row, a few at a time, each with its own temporary ``--matches`` folder. A run
completes when the program exits with 0, logs ``Match finished after N turns`` with the number asked
for, logs no error, and leaves a file that reads as the open next turn. It prints one Markdown table.

``python -m tools.play_matrix figures <match file> ...`` reads finished or partly played files and
prints numbers only: the model calls, tokens, cost, time and outcomes of the ``consultation``
records. It never opens a ``consultation_exchange`` record and prints no free text and no path.

This tool cannot spend money. It always removes ``AGENT_WARS_OPENROUTER_KEY`` from the environment of
the host it starts, and it has no way to pass a model or a load to the host.
"""

from __future__ import annotations

import argparse
import json
import os
import re
import shutil
import sqlite3
import subprocess
import sys
import tempfile
import time
import zlib
from collections import Counter, defaultdict
from contextlib import closing
from concurrent.futures import ThreadPoolExecutor
from dataclasses import dataclass, field
from pathlib import Path
from typing import Any, Final, Iterable, Sequence
from tools.repo_paths import REPOSITORY_ROOT

REPOSITORY: Final[Path] = REPOSITORY_ROOT
KEY_VARIABLE: Final[str] = "AGENT_WARS_OPENROUTER_KEY"
HOST_PROGRAM: Final[Path] = REPOSITORY / "AgentWars.Host" / "bin" / "Debug" / "net10.0" / "AgentWars.Host.dll"
RUN_TIME_LIMIT_SECONDS: Final[int] = 900
AI_TURNS: Final[int] = 20
HUMAN_TURNS: Final[int] = 10
SEEDS: Final[tuple[int, ...]] = (1, 2)
AI_ROWS: Final[tuple[tuple[str, range], ...]] = (
    ("global", range(2, 7)),
    ("western_europe", range(2, 5)),
    ("caribbean", range(2, 5)),
    ("eastern_asia", range(2, 5)),
    ("southern_africa", range(2, 5)),
    ("western_asia_north", range(2, 5)),
    ("southern_europe", range(2, 7)),
)
HUMAN_ROWS: Final[tuple[tuple[str, range], ...]] = (
    ("global", range(2, 7)),
    ("southern_europe", range(2, 7)),
)
FINISHED_LINE: Final[re.Pattern[str]] = re.compile(r"^(?:\d\d:\d\d:\d\d\.\d{3} )?Match finished after (\d+) turns?\s*$", re.MULTILINE)
ERROR_LINE: Final[re.Pattern[str]] = re.compile(r"\b(error|exception|unhandled|fatal)\b", re.IGNORECASE)
FORBIDDEN_RECORDS: Final[tuple[str, ...]] = ("consultation", "consultation_exchange")


@dataclass(frozen=True)
class Row:
    """One run of the matrix."""

    map_id: str
    seats: tuple[str, ...]
    seed: int
    turns: int
    battles: bool

    @property
    def label(self) -> str:
        """
        Why this exists:
            Name a run in the table and in the failure messages.
        When to use:
            When a row is printed.
        What to expect:
            Text such as ``global 4 seats seed 1``, with no path.
        """
        return f"{self.map_id} {len(self.seats)} seats seed {self.seed}"


@dataclass
class Outcome:
    """What one run did."""

    row: Row
    seconds: float = 0.0
    open_turn: int | None = None
    battles: int = 0
    problems: list[str] = field(default_factory=list)
    log: Path | None = None

    @property
    def passed(self) -> bool:
        """
        Why this exists:
            Say whether the run completed.
        When to use:
            When the table and the exit code are made.
        What to expect:
            True when no problem was found.
        """
        return not self.problems


def ai_rows() -> list[Row]:
    """
    Why this exists:
        Name the rows of the matrix of matches between scripted commanders.
    When to use:
        By the ``ai`` command.
    What to expect:
        50 rows of 20 turns each, with AI-only battles on, for seeds 1 and 2.
    """
    return [
        Row(map_id, ("ai",) * sides, seed, AI_TURNS, True)
        for seed in SEEDS
        for map_id, counts in AI_ROWS
        for sides in counts
    ]


def human_rows() -> list[Row]:
    """
    Why this exists:
        Name the rows of the matrix of matches with human seats only.
    When to use:
        By the ``humans`` command.
    What to expect:
        10 rows of 10 turns each, with seed 1.
    """
    return [Row(map_id, ("human",) * seats, 1, HUMAN_TURNS, False) for map_id, counts in HUMAN_ROWS for seats in counts]


def child_environment(parent: dict[str, str] | None = None) -> dict[str, str]:
    """
    Why this exists:
        Make sure that no run can reach a real model, whatever the parent's environment holds.
    When to use:
        For every host that the tool starts.
    What to expect:
        A copy of the environment without the key variable.
    """
    environment = dict(os.environ if parent is None else parent)
    for name in [name for name in environment if name.upper() == KEY_VARIABLE]:
        del environment[name]
    return environment


def build_command(program: Path, row: Row, matches: Path, logs: Path | None = None) -> list[str]:
    """
    Why this exists:
        Make the host's command line of a row, and nothing else.
    When to use:
        Before each run.
    What to expect:
        A ``local`` command with seats, map, turns, seed, the matches folder and, when given, the logs folder, and with no model, load or key option.
    """
    command = [
        "dotnet",
        str(program),
        "local",
        "--seats",
        ",".join(row.seats),
        "--map",
        row.map_id,
        "--turns",
        str(row.turns),
        "--seed",
        str(row.seed),
    ]
    if row.battles:
        command += ["--ai-only-battles", "random"]
    command += ["--matches", str(matches)]
    return command if logs is None else command + ["--logs", str(logs)]


def find_log_problems(row: Row, exit_code: int | None, log: str) -> list[str]:
    """
    Why this exists:
        Judge a run by its exit code and its console log.
    When to use:
        After the program ended.
    What to expect:
        A list that is empty when the exit code was 0, the finish line named the turns asked for, and no line reads as an error.
    """
    problems: list[str] = []
    if exit_code != 0:
        problems.append(f"Exit code {exit_code}")
    finished = FINISHED_LINE.findall(log)
    if len(finished) != 1:
        problems.append("No single 'Match finished' line")
    elif int(finished[0]) != row.turns:
        problems.append(f"Finished after {finished[0]} turns, not {row.turns}")
    problems += [f"Log line: {line.strip()[:120]}" for line in log.splitlines() if ERROR_LINE.search(line)]
    return problems


def read_open_turn(connection: sqlite3.Connection) -> int | None:
    """
    Why this exists:
        Read the turn that a file is waiting on.
    When to use:
        By the file checks and by ``figures``.
    What to expect:
        The turn number of the one ``turn_state`` row, or None when there is none.
    """
    found = connection.execute("SELECT turn_number FROM turn_state").fetchone()
    return None if found is None else int(found[0])


def open_read_only(file: Path) -> sqlite3.Connection:
    """
    Why this exists:
        Open a match file so that nothing can change it.
    When to use:
        Whenever the tool reads a file.
    What to expect:
        A read-only connection.
    """
    return sqlite3.connect(f"{file.resolve().as_uri()}?mode=ro", uri=True)


def inspect_file(row: Row, file: Path) -> tuple[int | None, int, list[str]]:
    """
    Why this exists:
        Check that a run left a file that reads as the open next turn, and count its battles.
    When to use:
        After a run that logged its finish.
    What to expect:
        The open turn, the number of battles, and the problems found.
    """
    problems: list[str] = []
    with closing(open_read_only(file)) as connection:
        open_turn = read_open_turn(connection)
        counts = dict(connection.execute("SELECT record_type, COUNT(*) FROM match_records GROUP BY record_type"))
    if open_turn != row.turns + 1:
        problems.append(f"The file is open on turn {open_turn}, not {row.turns + 1}")
    problems += [f"The file holds {counts[name]} {name} records" for name in FORBIDDEN_RECORDS if counts.get(name)]
    return open_turn, int(counts.get("battle_started", 0)), problems


def find_match_file(folder: Path) -> Path | None:
    """
    Why this exists:
        Find the one file that a run wrote into its own folder.
    When to use:
        After a run.
    What to expect:
        The file, or None when there is none.
    """
    files = sorted(folder.glob("*.sqlite"))
    return files[0] if len(files) == 1 else None


def run_row(program: Path, row: Row, keep_root: Path) -> Outcome:
    """
    Why this exists:
        Play one row and judge it.
    When to use:
        Once for each row, on a worker thread.
    What to expect:
        An outcome. A passing run deletes its folder. A failed run keeps its log in ``keep_root``.
    """
    outcome = Outcome(row)
    folder = Path(tempfile.mkdtemp(prefix="matrix-"))
    started = _now()
    try:
        completed = subprocess.run(
            build_command(program, row, folder / "matches", folder / "logs"),
            env=child_environment(),
            capture_output=True,
            text=True,
            encoding="utf-8",
            errors="replace",
            timeout=RUN_TIME_LIMIT_SECONDS,
            check=False,
        )
        exit_code: int | None = completed.returncode
        log = completed.stdout + completed.stderr
    except subprocess.TimeoutExpired as expired:
        exit_code = None
        log = f"{expired.stdout or ''}"
        outcome.problems.append(f"Timed out after {RUN_TIME_LIMIT_SECONDS} seconds")
    outcome.seconds = _now() - started
    outcome.problems += find_log_problems(row, exit_code, log) if exit_code is not None else []
    file = find_match_file(folder / "matches")
    if file is None:
        outcome.problems.append("No single match file was written")
    else:
        try:
            outcome.open_turn, outcome.battles, file_problems = inspect_file(row, file)
            outcome.problems += file_problems
        except sqlite3.Error as error:
            outcome.problems.append(f"The file does not read: {error.__class__.__name__}")
    if outcome.passed:
        shutil.rmtree(folder, ignore_errors=True)
    else:
        keep_root.mkdir(parents=True, exist_ok=True)
        outcome.log = keep_root / f"{row.map_id}-{len(row.seats)}-{row.seed}.log"
        outcome.log.write_text(log, encoding="utf-8")
        shutil.rmtree(folder, ignore_errors=True)
    return outcome


def _now() -> float:
    """Reads a monotonic clock in seconds."""
    return time.monotonic()


def render_table(outcomes: Sequence[Outcome]) -> str:
    """
    Why this exists:
        Print the matrix as one Markdown table.
    When to use:
        After every row ran.
    What to expect:
        A header, one line for each row, and a total line.
    """
    lines = ["| Map | Seats | Seed | Turns | Battles | Seconds | Result |", "|---|---|---|---|---|---|---|"]
    for outcome in outcomes:
        row = outcome.row
        result = "pass" if outcome.passed else "FAIL: " + "; ".join(outcome.problems).replace("|", "/")
        lines.append(f"| {row.map_id} | {len(row.seats)} | {row.seed} | {row.turns} | {outcome.battles} | {outcome.seconds:.0f} | {result} |")
    failed = sum(1 for outcome in outcomes if not outcome.passed)
    battles = sum(outcome.battles for outcome in outcomes)
    lines.append("")
    lines.append(f"{len(outcomes)} runs, {len(outcomes) - failed} passed, {failed} failed, {battles} battles.")
    return "\n".join(lines)


def build_host() -> None:
    """
    Why this exists:
        Build the host once, so that every run starts the same built program.
    When to use:
        Before the first run, unless ``--no-build`` is given.
    What to expect:
        The host is built, or the tool exits with the build's code.
    """
    completed = subprocess.run(["dotnet", "build", str(REPOSITORY / "AgentWars.Host"), "-nologo", "-v", "q"], env=child_environment(), check=False)
    if completed.returncode != 0:
        raise SystemExit(completed.returncode)


def play(rows: Sequence[Row], program: Path, jobs: int) -> list[Outcome]:
    """
    Why this exists:
        Run the rows a few at a time.
    When to use:
        By the ``ai`` and ``humans`` commands.
    What to expect:
        The outcomes in the order of the rows.
    """
    keep_root = Path(tempfile.mkdtemp(prefix="matrix-failures-"))
    with ThreadPoolExecutor(max_workers=max(1, jobs)) as pool:
        outcomes = list(pool.map(lambda row: run_row(program, row, keep_root), rows))
    if any(not outcome.passed for outcome in outcomes):
        print(f"Logs of failed runs are in {keep_root}", file=sys.stderr)
    else:
        shutil.rmtree(keep_root, ignore_errors=True)
    return outcomes


def parse_seconds(text: Any) -> float:
    """
    Why this exists:
        Read the elapsed time of a consultation, which the host writes as ``[d.]hh:mm:ss[.fffffff]``.
    When to use:
        By ``figures``.
    What to expect:
        Seconds, or 0 for something that is not a time.
    """
    if isinstance(text, (int, float)):
        return float(text)
    match = re.fullmatch(r"(?:(\d+)\.)?(\d+):(\d+):(\d+(?:\.\d+)?)", str(text))
    if match is None:
        return 0.0
    days, hours, minutes, seconds = match.groups()
    return int(days or 0) * 86400 + int(hours) * 3600 + int(minutes) * 60 + float(seconds)


def pick(data: dict[str, Any], name: str) -> Any:
    """
    Why this exists:
        Read a field whatever the case of its name.
    When to use:
        By ``figures``.
    What to expect:
        The value, or None.
    """
    for key, value in data.items():
        if key.lower() == name.lower():
            return value
    return None


def read_consultations(file: Path) -> tuple[int | None, list[dict[str, Any]]]:
    """
    Why this exists:
        Read the open turn and the ``consultation`` records of a file, and nothing else.
    When to use:
        By ``figures``.
    What to expect:
        The records as dictionaries. The query names only the type ``consultation``, so no exchange is read.
    """
    records: list[dict[str, Any]] = []
    with closing(open_read_only(file)) as connection:
        open_turn = read_open_turn(connection)
        for (payload,) in connection.execute("SELECT payload FROM match_records WHERE record_type = 'consultation' ORDER BY sequence"):
            records.append(json.loads(zlib.decompress(payload, -15)))
    return open_turn, records


def summarize(open_turn: int | None, records: Iterable[dict[str, Any]], number: int) -> list[str]:
    """
    Why this exists:
        Turn the consultation records of one file into lines of numbers.
    When to use:
        By ``figures``, once for each file.
    What to expect:
        Markdown lines with the open turn, a table of each seat's tallies, the outcomes by scope, and the turns each seat was consulted on.
    """
    tallies: dict[str, Counter[str]] = defaultdict(Counter)
    outcomes: Counter[tuple[str, str, str]] = Counter()
    turns: dict[str, set[int]] = defaultdict(set)
    for record in records:
        seat = str(pick(record, "Seat"))
        place, spend, end = pick(record, "Place"), pick(record, "Spend"), pick(record, "End")
        scope = "battle" if pick(place, "Battle") else "strategic"
        tally = tallies[seat]
        tally["consultations"] += 1
        tally["calls"] += int(pick(spend, "Calls") or 0)
        tally["rounds"] += int(pick(spend, "Attempts") or 0)
        tally["tokens in"] += int(pick(spend, "TokensIn") or 0)
        tally["tokens out"] += int(pick(spend, "TokensOut") or 0)
        tally["microdollars"] += round(float(pick(spend, "Cost") or 0) * 1_000_000)
        tally["milliseconds"] += round(parse_seconds(pick(end, "Elapsed")) * 1000)
        outcomes[(seat, scope, str(pick(end, "Outcome")))] += 1
        if scope == "strategic":
            turns[seat].add(int(pick(place, "Turn")))
    lines = [f"### File {number}", "", f"Open turn: {open_turn}", ""]
    lines += ["| Seat | Consultations | Calls | Rounds | Tokens in | Tokens out | Cost (USD) | Seconds |", "|---|---|---|---|---|---|---|---|"]
    for seat in sorted(tallies):
        tally = tallies[seat]
        lines.append(
            f"| {seat} | {tally['consultations']} | {tally['calls']} | {tally['rounds']} | {tally['tokens in']} | {tally['tokens out']} "
            f"| {tally['microdollars'] / 1_000_000:.4f} | {tally['milliseconds'] / 1000:.1f} |"
        )
    lines += ["", "| Seat | Scope | Outcome | Count |", "|---|---|---|---|"]
    lines += [f"| {seat} | {scope} | {outcome} | {count} |" for (seat, scope, outcome), count in sorted(outcomes.items())]
    lines += ["", "Turns consulted:", ""]
    lines += [f"- {seat}: {', '.join(str(turn) for turn in sorted(turns[seat])) or 'none'}" for seat in sorted(tallies)]
    total = sum(tally["microdollars"] for tally in tallies.values()) / 1_000_000
    lines += ["", f"Total cost of the file (USD): {total:.4f}"]
    return lines


def figures(files: Sequence[Path]) -> str:
    """
    Why this exists:
        Print the numbers of finished or partly played match files.
    When to use:
        By the ``figures`` command.
    What to expect:
        Markdown with numbers only. Files are named by their number in the list, never by path.
    """
    lines: list[str] = []
    for number, file in enumerate(files, start=1):
        open_turn, records = read_consultations(file)
        lines += summarize(open_turn, records, number) + [""]
    return "\n".join(lines).rstrip()


def main(argv: list[str] | None = None) -> int:
    """
    Why this exists:
        The command line of the tool.
    When to use:
        When the module runs.
    What to expect:
        Exit code 0 when every row passed or the figures were printed, and 1 when a row failed.
    """
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest="command", required=True)
    for name, text in (("ai", "Matches between scripted commanders"), ("humans", "Matches with human seats only")):
        sub = commands.add_parser(name, help=text)
        sub.add_argument("--jobs", type=int, default=4, help="Runs at the same time")
        sub.add_argument("--output", type=Path, help="Write the table to this file too")
        sub.add_argument("--no-build", action="store_true", help="Use the host as it was built")
    sub = commands.add_parser("figures", help="Numbers of match files")
    sub.add_argument("files", nargs="+", type=Path)
    arguments = parser.parse_args(argv)
    if arguments.command == "figures":
        print(figures(arguments.files))
        return 0
    if not arguments.no_build:
        build_host()
    rows = ai_rows() if arguments.command == "ai" else human_rows()
    outcomes = play(rows, HOST_PROGRAM, arguments.jobs)
    table = render_table(outcomes)
    print(table)
    if arguments.output is not None:
        arguments.output.write_text(table + "\n", encoding="utf-8")
    return 0 if all(outcome.passed for outcome in outcomes) else 1


if __name__ == "__main__":
    sys.exit(main())
