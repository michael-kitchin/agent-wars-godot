"""Tests for tools.set_version, on copies of the repository's own version files."""

from __future__ import annotations

import contextlib
import io
import tempfile
import unittest
from pathlib import Path

from tools import set_version
from tools.repo_paths import REPOSITORY_ROOT


class SetVersionTests(unittest.TestCase):
    """Setting, showing and refusing versions in a copy of every file that holds the version."""

    def setUp(self) -> None:
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        self.root = Path(holder.name)
        for relative in {place.path for place in set_version.PLACES}:
            target = self.root / relative
            target.parent.mkdir(parents=True, exist_ok=True)
            # CRLF on every system, so that the test proves the line endings stay even where git checks out LF.
            text = (REPOSITORY_ROOT / relative).read_bytes().replace(b"\r\n", b"\n")
            target.write_bytes(text.replace(b"\n", b"\r\n"))

    def run_tool(self, *argv: str) -> tuple[int, str]:
        """Runs the command line on the copy and returns the exit code and what it printed."""
        output = io.StringIO()
        with contextlib.redirect_stdout(output):
            code = set_version.main(list(argv), root=self.root)
        return code, output.getvalue()

    def read(self, relative: str) -> bytes:
        """The bytes of a copied file."""
        return (self.root / relative).read_bytes()

    def test_a_prerelease_version_reaches_every_place_and_keeps_line_endings(self) -> None:
        """Every place takes its form of the version, and the files' CRLF line endings stay."""
        before = {place.path: self.read(place.path).count(b"\r\n") for place in set_version.PLACES}
        code, _ = self.run_tool("0.2.0-preview.2")
        self.assertEqual(0, code)
        self.assertIn(b'config/version="0.2.0-preview.2"', self.read("AgentWars.Godot/project.godot"))
        self.assertIn(b"<Version>0.2.0-preview.2</Version>", self.read("AgentWars.Godot/AgentWars.Godot.csproj"))
        self.assertIn(b"<Version>0.2.0-preview.2</Version>", self.read("AgentWars.Host/AgentWars.Host.csproj"))
        presets = self.read("AgentWars.Godot/export_presets.cfg")
        for line in (b'file_version="0.2.0.0"', b'product_version="0.2.0.0"', b'short_version="0.2.0"', b'/version="0.2.0"'):
            self.assertIn(line, presets)
        self.assertIn(b'placeholder: "0.2.0-preview.2"', self.read(".github/ISSUE_TEMPLATE/bug_report.yml"))
        for relative, count in before.items():
            self.assertEqual(count, self.read(relative).count(b"\r\n"), relative)
            self.assertNotIn(b"\n", self.read(relative).replace(b"\r\n", b""), relative)
        self.assertEqual((0, "0.2.0-preview.2\n"), self.run_tool("--show"))

    def test_setting_the_same_version_changes_nothing(self) -> None:
        """A second run with the same version writes no file."""
        self.run_tool("1.0.0")
        snapshot = {place.path: self.read(place.path) for place in set_version.PLACES}
        code, printed = self.run_tool("1.0.0")
        self.assertEqual(0, code)
        self.assertIn("already holds", printed)
        self.assertEqual(snapshot, {place.path: self.read(place.path) for place in set_version.PLACES})

    def test_malformed_versions_are_refused(self) -> None:
        """A leading v, build metadata, a missing number, a leading zero and a number Windows cannot hold."""
        for text in ("v1.0.0", "1.0.0+abc", "1.0", "01.0.0", "1.0.0-", "1.0.0-preview..1", "70000.0.0"):
            with self.subTest(text=text), self.assertRaises(set_version.VersionError):
                set_version.parse_version(text)
        self.assertEqual((0, 1, 0), set_version.parse_version("0.1.0-preview.1").numbers)
        code, _ = self.run_tool("v1.0.0")
        self.assertEqual(2, code)

    def test_a_missing_line_leaves_every_file_unchanged(self) -> None:
        """When one place cannot be found, no file is written."""
        csproj = self.root / "AgentWars.Host" / "AgentWars.Host.csproj"
        csproj.write_bytes(csproj.read_bytes().replace(b"<Version>", b"<NotVersion>").replace(b"</Version>", b"</NotVersion>"))
        snapshot = {place.path: self.read(place.path) for place in set_version.PLACES}
        code, printed = self.run_tool("0.3.0")
        self.assertEqual(1, code)
        self.assertIn("Nothing was changed", printed)
        self.assertEqual(snapshot, {place.path: self.read(place.path) for place in set_version.PLACES})


if __name__ == "__main__":
    unittest.main()
