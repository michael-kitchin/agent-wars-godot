"""Tests for tools.play_matrix that never start the host for real."""

from __future__ import annotations

import json
import os
import sqlite3
import subprocess
import tempfile
import unittest
import zlib
from contextlib import closing
from pathlib import Path
from typing import Any
from unittest import mock

from tools import play_matrix as matrix

MADE_UP_KEY = "sk-or-made-up-for-a-test"
MARKER = "MARKERWORD"


def pack(payload: Any) -> bytes:
    """Makes a record payload in the form that the host writes: raw deflate over JSON."""
    compressor = zlib.compressobj(wbits=-15)
    return compressor.compress(json.dumps(payload).encode("utf-8")) + compressor.flush()


def write_match_file(file: Path, open_turn: int, records: list[tuple[str, Any]]) -> None:
    """Makes a file with the two tables that the tool reads."""
    with closing(sqlite3.connect(file)) as connection:
        connection.execute("CREATE TABLE turn_state (id INTEGER PRIMARY KEY, phase TEXT, turn_number INTEGER)")
        connection.execute("INSERT INTO turn_state VALUES (1, 'planning', ?)", (open_turn,))
        connection.execute("CREATE TABLE match_records (sequence INTEGER PRIMARY KEY AUTOINCREMENT, record_type TEXT, payload BLOB)")
        connection.executemany("INSERT INTO match_records (record_type, payload) VALUES (?, ?)", [(kind, pack(body)) for kind, body in records])
        connection.commit()


def consultation(seat: str, turn: int, battle: str | None = None, outcome: str = "Finished", cost: float = 0.01) -> dict[str, Any]:
    """Makes one consultation summary in the shape of the host's JSON."""
    return {
        "Seat": seat,
        "Kind": "Orders",
        "Place": {"Turn": turn, "Battle": battle, "Beat": 0},
        "Model": {"ModelId": "test/model", "Effort": None, "Sort": "Price"},
        "Spend": {"Calls": 2, "Attempts": 3, "TokensIn": 1000, "TokensOut": 100, "TokensCached": 0, "Cost": cost, "ToolCounts": {}, "OrdersByKind": {}},
        "End": {"Outcome": outcome, "HttpStatus": None, "Elapsed": "00:00:02.5000000"},
    }


class RowTests(unittest.TestCase):
    """The rows of the matrix."""

    def test_ai_matrix_has_fifty_rows_of_twenty_turns(self) -> None:
        """Seeds 1 and 2 over 25 map and side rows."""
        rows = matrix.ai_rows()
        self.assertEqual(50, len(rows))
        self.assertEqual({20}, {row.turns for row in rows})
        self.assertEqual({1, 2}, {row.seed for row in rows})
        self.assertEqual(5, len([row for row in rows if row.map_id == "global" and row.seed == 1]))
        self.assertEqual(5, len([row for row in rows if row.map_id == "southern_europe" and row.seed == 1]))
        self.assertEqual(3, len([row for row in rows if row.map_id == "caribbean" and row.seed == 1]))

    def test_human_matrix_has_ten_rows_of_ten_turns(self) -> None:
        """Two to six human seats on two maps."""
        rows = matrix.human_rows()
        self.assertEqual(10, len(rows))
        self.assertEqual({10}, {row.turns for row in rows})
        self.assertEqual({("human",) * count for count in range(2, 7)}, {row.seats for row in rows})


class NoMoneyTests(unittest.TestCase):
    """The tool cannot reach a real model."""

    def test_child_environment_never_holds_the_key(self) -> None:
        """A key in the parent, in any case, is removed."""
        with mock.patch.dict(os.environ, {matrix.KEY_VARIABLE: MADE_UP_KEY, "PATH": os.environ.get("PATH", "")}):
            self.assertNotIn(matrix.KEY_VARIABLE, matrix.child_environment())
        self.assertNotIn(matrix.KEY_VARIABLE, matrix.child_environment({matrix.KEY_VARIABLE.lower(): MADE_UP_KEY, "X": "1"}))
        self.assertEqual("1", matrix.child_environment({"X": "1"})["X"])

    def test_commands_hold_no_model_or_load_option(self) -> None:
        """No row of either matrix builds a command with one of them."""
        for row in matrix.ai_rows() + matrix.human_rows():
            command = matrix.build_command(Path("host.dll"), row, Path("matches"))
            for forbidden in ("--ai-models", "--load", "--ai-efforts", "--ai-sorts", "--consult", MADE_UP_KEY):
                self.assertNotIn(forbidden, command)

    def test_the_command_gives_the_run_a_logs_folder_of_its_own(self) -> None:
        """A run never writes its log file to the default folder."""
        command = matrix.build_command(Path("host.dll"), matrix.ai_rows()[0], Path("matches"), Path("logs"))
        self.assertEqual(["--logs", "logs"], command[-2:])

    def test_a_started_run_gets_no_key_and_no_model_argument(self) -> None:
        """The process that run_row starts, seen from outside, with a made-up key in the parent."""
        seen: dict[str, Any] = {}

        def fake_run(command: list[str], **options: Any) -> subprocess.CompletedProcess[str]:
            seen["command"], seen["env"] = command, options["env"]
            return subprocess.CompletedProcess(command, 1, "", "")

        row = matrix.ai_rows()[0]
        with tempfile.TemporaryDirectory() as keep, mock.patch.dict(os.environ, {matrix.KEY_VARIABLE: MADE_UP_KEY}), mock.patch.object(subprocess, "run", fake_run):
            outcome = matrix.run_row(Path("host.dll"), row, Path(keep))
        self.assertNotIn(matrix.KEY_VARIABLE, seen["env"])
        self.assertNotIn("--ai-models", seen["command"])
        self.assertNotIn("--load", seen["command"])
        self.assertFalse(outcome.passed)


class LogTests(unittest.TestCase):
    """What counts as a completed run."""

    ROW = matrix.Row("global", ("ai", "ai"), 1, 20, True)

    def test_a_clean_run_has_no_problems(self) -> None:
        """Exit 0 and the finish line with the turns asked for."""
        self.assertEqual([], matrix.find_log_problems(self.ROW, 0, "Listening\nMatch finished after 20 turns\n"))

    def test_a_stamped_finish_line_counts(self) -> None:
        """The host's log puts the time of day in front of each line."""
        self.assertEqual([], matrix.find_log_problems(self.ROW, 0, "09:05:03.007 Listening\n09:05:03.912 Match finished after 20 turns\n"))

    def test_each_failure_is_reported(self) -> None:
        """A bad exit code, a wrong turn count, a missing line and an error line."""
        self.assertIn("Exit code 1", matrix.find_log_problems(self.ROW, 1, "Match finished after 20 turns"))
        self.assertIn("Finished after 19 turns, not 20", matrix.find_log_problems(self.ROW, 0, "Match finished after 19 turns"))
        self.assertIn("No single 'Match finished' line", matrix.find_log_problems(self.ROW, 0, "nothing"))
        self.assertTrue(any("Log line" in text for text in matrix.find_log_problems(self.ROW, 0, "An error happened\nMatch finished after 20 turns")))


class FileTests(unittest.TestCase):
    """What a file must hold after a run."""

    ROW = matrix.Row("global", ("ai", "ai"), 1, 3, True)

    def test_open_next_turn_and_battles_are_read(self) -> None:
        """The turn after the last, no consultation, and the count of battles."""
        with tempfile.TemporaryDirectory() as folder:
            file = Path(folder) / "m.sqlite"
            write_match_file(file, 4, [("battle_started", {}), ("battle_started", {}), ("orders_committed", {})])
            self.assertEqual((4, 2, []), matrix.inspect_file(self.ROW, file))

    def test_wrong_turn_and_consultation_records_are_problems(self) -> None:
        """A file that stopped early, or that holds a model's record."""
        with tempfile.TemporaryDirectory() as folder:
            file = Path(folder) / "m.sqlite"
            write_match_file(file, 3, [("consultation", consultation("seat1", 1))])
            _, _, problems = matrix.inspect_file(self.ROW, file)
            self.assertEqual(["The file is open on turn 3, not 4", "The file holds 1 consultation records"], problems)

    def test_table_names_a_failure_and_totals(self) -> None:
        """One passing and one failing row."""
        good = matrix.Outcome(self.ROW, seconds=3.2, battles=2)
        bad = matrix.Outcome(self.ROW, problems=["Exit code 1"])
        table = matrix.render_table([good, bad])
        self.assertIn("| pass |", table)
        self.assertIn("FAIL: Exit code 1", table)
        self.assertIn("2 runs, 1 passed, 1 failed, 2 battles.", table)


class FiguresTests(unittest.TestCase):
    """The numbers of finished files."""

    def test_figures_count_calls_cost_and_turns(self) -> None:
        """Two seats, one failed outcome and one battle consultation."""
        records = [
            ("consultation", consultation("seat1", 1)),
            ("consultation", consultation("seat1", 2, outcome="Failed", cost=0.02)),
            ("consultation", consultation("seat2", 1)),
            ("consultation", consultation("seat2", 1, battle="b1")),
        ]
        with tempfile.TemporaryDirectory() as folder:
            file = Path(folder) / "m.sqlite"
            write_match_file(file, 3, records)
            text = matrix.figures([file])
        self.assertIn("Open turn: 3", text)
        self.assertIn("| seat1 | 2 | 4 | 6 | 2000 | 200 | 0.0300 | 5.0 |", text)
        self.assertIn("| seat1 | strategic | Failed | 1 |", text)
        self.assertIn("| seat2 | battle | Finished | 1 |", text)
        self.assertIn("- seat1: 1, 2", text)
        self.assertIn("Total cost of the file (USD): 0.0500", text)

    def test_figures_print_no_free_text_and_no_path(self) -> None:
        """A marker word in every text, an exchange included, and the folder name, never come out."""
        spoiled = consultation("seat1", 1)
        spoiled["Model"]["ModelId"] = f"{MARKER}/model"
        records = [
            ("consultation", spoiled),
            ("consultation_exchange", {"Request": MARKER, "Reply": MARKER}),
            ("orders_committed", {"Reason": MARKER}),
        ]
        with tempfile.TemporaryDirectory(prefix="folder-marker-") as folder:
            file = Path(folder) / "secret-name.sqlite"
            write_match_file(file, 2, records)
            text = matrix.figures([file])
        self.assertNotIn(MARKER, text)
        self.assertNotIn("secret-name", text)
        self.assertNotIn("folder-marker-", text)
        self.assertIn("### File 1", text)

    def test_figures_only_read_the_consultation_type(self) -> None:
        """The query never names the exchange type."""
        source = Path(matrix.__file__).read_text(encoding="utf-8")
        self.assertNotIn("record_type = 'consultation_exchange'", source)
        self.assertIn("record_type = 'consultation' ORDER BY", source)


if __name__ == "__main__":
    unittest.main()
