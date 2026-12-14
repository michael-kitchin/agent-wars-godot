"""Tests for tools.measure_busy_map that never start Godot."""

from __future__ import annotations

import json
import unittest
import urllib.request
from typing import Any

from tools import measure_busy_map as busy


def view(worst: float = 20.0, calls: int = 2, saves: int = 8, failures: int = 0) -> dict[str, Any]:
    """Makes one view of a result."""
    return {
        "frames": 300,
        "average_ms": 5.0,
        "p99_ms": 9.0,
        "worst_ms": worst,
        "busy": {"calls": calls, "saves": saves, "failures": failures},
    }


def result(**changes: Any) -> dict[str, Any]:
    """Makes a good result with the four views, then applies the changes."""
    data: dict[str, Any] = {"refusal": None, "views": {name: view() for name in busy.VIEW_NAMES}}
    data.update(changes)
    return data


class VerdictTests(unittest.TestCase):
    """What counts as a pass."""

    def test_good_result_has_no_problems(self) -> None:
        """Fast frames, calls and saves pass."""
        self.assertEqual([], busy.find_verdict_problems(result()))

    def test_worst_frame_at_the_limit_passes_and_over_it_fails(self) -> None:
        """The limit is inclusive."""
        at_limit = result(views={name: view(worst=100.0) for name in busy.VIEW_NAMES})
        over = result(views={**result()["views"], "close": view(worst=100.5)})
        self.assertEqual([], busy.find_verdict_problems(at_limit))
        self.assertEqual(1, len(busy.find_verdict_problems(over)))

    def test_refusal_fails(self) -> None:
        """A refusal is a failure whatever else it holds."""
        self.assertEqual(["Refused: wrong size"], busy.find_verdict_problems(result(refusal="wrong size")))

    def test_view_without_a_call_or_a_save_fails(self) -> None:
        """Each of them is needed."""
        no_call = result(views={**result()["views"], "wide": view(calls=0)})
        no_save = result(views={**result()["views"], "wide": view(saves=0)})
        self.assertIn("The wide view had no finished call", busy.find_verdict_problems(no_call))
        self.assertIn("The wide view had no finished save", busy.find_verdict_problems(no_save))

    def test_failed_call_or_save_fails(self) -> None:
        """A failure means the load did not do its work."""
        problems = busy.find_verdict_problems(result(views={**result()["views"], "middle": view(failures=1)}))
        self.assertEqual(["The middle view had 1 failed calls or saves"], problems)

    def test_missing_view_or_missing_counts_fail(self) -> None:
        """A run without the load, or without a view, is not a pass."""
        plain = view()
        del plain["busy"]
        self.assertIn("No view named close was measured", busy.find_verdict_problems({"views": {"wide": view(), "middle": view()}}))
        self.assertIn("The wide view has no counts of the load", busy.find_verdict_problems({"views": {"wide": plain, "middle": view(), "close": view(), "closest": view()}}))


class ServerTests(unittest.TestCase):
    """The fake model server."""

    def test_reply_is_valid_and_about_the_size_of_a_real_one(self) -> None:
        """The body parses as a chat reply of at least 60,000 characters."""
        parsed = json.loads(busy.make_reply_body())
        self.assertGreaterEqual(len(parsed["choices"][0]["message"]["content"]), 60_000)

    def test_server_answers_a_post_in_pieces_on_loopback(self) -> None:
        """The reply arrives whole, and the address is on this machine."""
        server = busy.ModelServer(pause_seconds=0.0)
        server.start()
        self.addCleanup(server.stop)
        self.assertTrue(server.address.startswith("http://127.0.0.1:"))
        request = urllib.request.Request(server.address + "chat/completions", data=b"{}" * 1000, method="POST")
        with urllib.request.urlopen(request, timeout=10) as response:
            body = response.read()
        self.assertEqual(json.loads(busy.make_reply_body()), json.loads(body))
        self.assertEqual(1, server.requests)


class CommandTests(unittest.TestCase):
    """The command that runs the client."""

    def test_editor_command_names_the_project_and_the_options(self) -> None:
        """Godot gets the project, then the options after the dashes."""
        from pathlib import Path

        command = busy.build_command(None, "godot", "global", Path("m.json"), "http://127.0.0.1:1/")
        self.assertEqual("godot", command[0])
        self.assertEqual(["--", "map=global", "measure=m.json", "busy=http://127.0.0.1:1/"], command[-4:])

    def test_exported_program_gets_only_the_options(self) -> None:
        """No project is named for an exported client."""
        from pathlib import Path

        command = busy.build_command("AgentWars.exe", None, "global", Path("m.json"), "http://127.0.0.1:1/")
        self.assertEqual(["AgentWars.exe", "--", "map=global", "measure=m.json", "busy=http://127.0.0.1:1/"], command)


if __name__ == "__main__":
    unittest.main()
