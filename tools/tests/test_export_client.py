"""Tests for tools.export_client that never start Godot."""

from __future__ import annotations

import tempfile
import unittest
from pathlib import Path

from tools import export_client as export


class CleanableTests(unittest.TestCase):
    """Which folders --clean may delete."""

    def test_folder_below_dist_is_cleanable(self) -> None:
        """A build folder under dist/ may be removed."""
        self.assertTrue(export.is_cleanable(export.DIST_DIR / "windows"))

    def test_dist_itself_and_other_folders_are_not(self) -> None:
        """dist/ itself, the repository and its parent are refused."""
        self.assertFalse(export.is_cleanable(export.DIST_DIR))
        self.assertFalse(export.is_cleanable(export.REPO_ROOT))
        self.assertFalse(export.is_cleanable(export.REPO_ROOT.parent))

    def test_dotdot_escape_is_refused(self) -> None:
        """A path that climbs out of dist/ is resolved before it is judged."""
        self.assertFalse(export.is_cleanable(export.DIST_DIR / ".." / "AgentWars.Godot"))


class ProblemTests(unittest.TestCase):
    """What counts as a failed export."""

    def make_folder(self, with_exe: bool, with_dll: bool) -> Path:
        """Makes an output folder with the chosen files."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        folder = Path(holder.name)
        if with_exe:
            (folder / export.PROGRAM_NAME).write_bytes(b"x")
        if with_dll:
            (folder / "data_AgentWars_windows_x86_64").mkdir()
            (folder / "data_AgentWars_windows_x86_64" / export.ASSEMBLY_NAME).write_bytes(b"x")
        return folder

    def test_good_export_has_no_problems(self) -> None:
        """Program, assembly, exit 0 and clean output pass."""
        self.assertEqual([], export.find_export_problems("done", 0, self.make_folder(True, True)))

    def test_missing_pieces_and_errors_are_reported(self) -> None:
        """Each failure shows as its own reason."""
        problems = export.find_export_problems("ERROR: bad\nno solution file", 1, self.make_folder(False, False))
        self.assertEqual(4, len(problems))

    def test_missing_ready_line_is_not_an_export_problem(self) -> None:
        """The ready line belongs to the start check, not to the export."""
        self.assertEqual([], export.find_export_problems("quiet", 0, self.make_folder(True, True)))


class PrepareTests(unittest.TestCase):
    """Refusing a folder that is not empty."""

    def test_empty_or_new_folder_is_accepted(self) -> None:
        """A missing folder is created."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        target = Path(holder.name) / "new"
        self.assertIsNone(export.prepare_output(target, clean=False))
        self.assertTrue(target.is_dir())

    def test_full_folder_is_refused_without_clean(self) -> None:
        """A folder with files stays untouched."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        (Path(holder.name) / "a.txt").write_text("a")
        self.assertIn("not empty", export.prepare_output(Path(holder.name), clean=False) or "")
        self.assertTrue((Path(holder.name) / "a.txt").exists())

    def test_clean_outside_dist_is_refused(self) -> None:
        """--clean never deletes a folder outside dist/."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        (Path(holder.name) / "a.txt").write_text("a")
        self.assertIn("--clean only", export.prepare_output(Path(holder.name), clean=True) or "")
        self.assertTrue((Path(holder.name) / "a.txt").exists())


if __name__ == "__main__":
    unittest.main()
