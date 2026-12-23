"""Checks the shared repository paths of the command line tools."""

from __future__ import annotations

import unittest
from pathlib import Path

from tools import export_client, generated_packs
from tools.repo_paths import DEFAULT_DATA_ROOT, GENERATED_ROOT, REPOSITORY_ROOT


class RepoPathsTests(unittest.TestCase):
    """Why this exists: the tools read one definition of the repository folders."""

    def test_root_holds_the_solution_file(self) -> None:
        self.assertTrue((REPOSITORY_ROOT / "AgentWars.slnx").is_file())

    def test_generated_root_is_under_the_root(self) -> None:
        self.assertEqual(REPOSITORY_ROOT / "data" / "generated", GENERATED_ROOT)

    def test_the_data_root_default_is_the_owner_folder(self) -> None:
        self.assertEqual("F:/Data", DEFAULT_DATA_ROOT.as_posix())

    def test_tools_that_keep_their_own_name_read_the_same_root(self) -> None:
        self.assertEqual(REPOSITORY_ROOT, export_client.REPO_ROOT)
        self.assertEqual(GENERATED_ROOT, generated_packs.DEFAULT_GENERATED_ROOT)
        self.assertIsInstance(REPOSITORY_ROOT, Path)


if __name__ == "__main__":
    unittest.main()
