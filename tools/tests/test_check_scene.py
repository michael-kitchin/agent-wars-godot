"""Tests for tools.check_scene that never start Godot."""

from __future__ import annotations

import tempfile
import unittest
from pathlib import Path

from tools import check_scene


class ScratchEnvironmentTests(unittest.TestCase):
    """The load check must keep the user's own Godot data out of its run."""

    def test_every_user_data_folder_moves_under_the_scratch_root(self) -> None:
        with tempfile.TemporaryDirectory() as scratch:
            root = Path(scratch)
            environment = check_scene.scratch_environment(root)
            for name in ("APPDATA", "LOCALAPPDATA", "HOME", "XDG_DATA_HOME", "XDG_CONFIG_HOME", "XDG_CACHE_HOME"):
                folder = Path(environment[name])
                self.assertEqual(root, folder.parent, name)
                self.assertTrue(folder.is_dir(), name)


if __name__ == "__main__":
    unittest.main()
