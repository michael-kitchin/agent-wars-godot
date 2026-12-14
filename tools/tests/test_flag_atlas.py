"""Tests the code selection of the flag atlas tool, which needs neither Godot nor the reference clone."""

from __future__ import annotations

import unittest

from tools.flag_atlas.build import codes_in_manifests, select_codes


class FlagAtlasSelectionTests(unittest.TestCase):
    """Checks which flags the tool keeps."""

    def test_codes_in_manifests_reads_only_subdivision_codes(self) -> None:
        manifests = [
            {"origin_units": [{"id": "AD", "iso_3166_2": None}, {"id": "AT-1", "iso_3166_2": "at-1"}]},
            {"origin_units": [{"id": "UA-40", "iso_3166_2": "UA-40"}]},
            {},
        ]
        self.assertEqual({"AT-1", "UA-40"}, codes_in_manifests(manifests))

    def test_select_codes_keeps_all_countries_and_only_used_subdivisions(self) -> None:
        countries, subdivisions = select_codes(
            ["README.md", "fr.svg", "ad.svg", "gb-eng.svg", "xk.svg"],
            ["ATTRIBUTION.md", "at-1.svg", "at-2.svg", "ua-40.svg"],
            {"AT-1", "UA-40", "ZZ-1"},
        )
        self.assertEqual(["AD", "FR", "XK"], countries)
        self.assertEqual(["AT-1", "UA-40"], subdivisions)


if __name__ == "__main__":
    unittest.main()
