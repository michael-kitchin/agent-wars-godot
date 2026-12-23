"""Tests of the guide that every download holds for the host with no player."""

from __future__ import annotations

import re
import unittest
from pathlib import Path

GUIDE = Path(__file__).resolve().parent.parent.parent / "doc" / "dedicated-host.md"
LINK_PATTERN = re.compile(r"\]\(([^)\s]+)")


class DedicatedHostGuideTests(unittest.TestCase):
    """What the copy in a download needs, because it is read outside the repository."""

    def test_every_link_is_an_absolute_web_address(self) -> None:
        """A relative link would point at nothing once the guide sits beside the program."""
        links = LINK_PATTERN.findall(GUIDE.read_text(encoding="utf-8"))
        self.assertTrue(links, "The guide has no links at all.")
        self.assertEqual([], [link for link in links if not link.startswith("https://")])

    def test_the_commands_name_the_host_program_of_each_platform(self) -> None:
        """The paths in the guide are the ones that the platform table names."""
        from tools.export_platforms import LINUX, MACOS, WINDOWS

        text = GUIDE.read_text(encoding="utf-8")
        for platform in (WINDOWS, LINUX, MACOS):
            host = f"{platform.host_program}"
            self.assertIn(host, text)
        self.assertIn("Agent Wars.app/Contents/Resources/data_AgentWars.Godot_macos_arm64", text)


if __name__ == "__main__":
    unittest.main()
