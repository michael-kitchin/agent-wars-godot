"""Tests of the chart tool. The shaping tests need no matplotlib, and the drawing test is skipped without it."""

from __future__ import annotations

import importlib.util
import tempfile
import unittest
from pathlib import Path

from tools.doc_charts import shaping
from tools.doc_charts.__main__ import main

MILESTONES = [
    {"label": "A1", "stage": "Core port", "domain": "Interface", "hours": "10.00", "total_tokens": "300", "cache_read_tokens": "250", "cache_write_tokens": "30", "output_tokens": "15", "input_tokens": "5"},
    {"label": "B1", "stage": "Groundwork", "domain": "Foundation", "hours": "30.00", "total_tokens": "100", "cache_read_tokens": "90", "cache_write_tokens": "5", "output_tokens": "4", "input_tokens": "1"},
    {"label": "Unattributed", "stage": "Unattributed", "domain": "Unattributed", "hours": "0.00", "total_tokens": "100", "cache_read_tokens": "100", "cache_write_tokens": "0", "output_tokens": "0", "input_tokens": "0"},
]


class ShapingTests(unittest.TestCase):
    """The pure part."""

    def test_shares_of_each_series_sum_to_100_and_unattributed_counts_in_tokens_only(self) -> None:
        shares = shaping.group_shares(MILESTONES, "stage", shaping.STAGE_ORDER)
        self.assertAlmostEqual(sum(s.hours_share for s in shares), 100)
        self.assertAlmostEqual(sum(s.token_share for s in shares), 100)
        self.assertEqual([s.name for s in shares], ["Groundwork", "Core port", "Unattributed"])
        self.assertEqual((shares[-1].hours, shares[-1].tokens), (0.0, 100))

    def test_milestone_rows_keep_the_file_order(self) -> None:
        shares = shaping.milestone_shares(MILESTONES)
        self.assertEqual([s.name for s in shares], ["A1", "B1", "Unattributed"])
        self.assertAlmostEqual(shares[0].hours_share, 25.0)

    def test_stacks_follow_the_stage_order_with_unattributed_last(self) -> None:
        stacks = shaping.kind_stacks(MILESTONES, shaping.STAGE_ORDER)
        self.assertEqual(list(stacks), ["Groundwork", "Core port", "Unattributed"])
        self.assertEqual(stacks["Core port"]["cache_read_tokens"], 250)
        models = [{"label": "A1", "model": "m1", "total_tokens": "300"}, {"label": "B1", "model": "m1", "total_tokens": "50"}, {"label": "B1", "model": "m2", "total_tokens": "50"}]
        by_model = shaping.model_stacks(MILESTONES, models, shaping.STAGE_ORDER)
        self.assertEqual(by_model["Groundwork"], {"m1": 50, "m2": 50})

    def test_the_upgrade_stage_comes_after_the_fixes_and_before_the_unattributed_row(self) -> None:
        rows = [*MILESTONES,
                {**MILESTONES[0], "label": "U1", "stage": "Godot 4.8 upgrade"},
                {**MILESTONES[0], "label": "F1", "stage": "Fixes and cleanup"}]
        expected = ["Groundwork", "Core port", "Fixes and cleanup", "Godot 4.8 upgrade", "Unattributed"]
        self.assertEqual([s.name for s in shaping.group_shares(rows, "stage", shaping.STAGE_ORDER)], expected)
        self.assertEqual(list(shaping.kind_stacks(rows, shaping.STAGE_ORDER)), expected)
        models = [{"label": row["label"], "model": "m1", "total_tokens": "1"} for row in rows]
        self.assertEqual(list(shaping.model_stacks(rows, models, shaping.STAGE_ORDER)), expected)

    def test_segments_are_in_local_time_seven_hours_behind_utc(self) -> None:
        segments = shaping.timeline_segments([{"label": "A1", "start_utc": "2026-12-12T05:00:00Z", "end_utc": "2026-12-12T06:00:00Z", "kind": "build"}])
        self.assertEqual((segments[0].start.hour, segments[0].start.day, segments[0].end.hour), (22, 11, 23))

    def test_a_missing_column_is_an_error_without_a_path(self) -> None:
        with tempfile.TemporaryDirectory() as folder:
            (Path(folder) / "x.csv").write_text("a,b\n1,2\n", encoding="utf-8")
            with self.assertRaises(shaping.ChartError) as caught:
                shaping.read_table(Path(folder), "x.csv", ("c",))
            self.assertNotIn(folder, str(caught.exception))

    def test_a_header_only_file_still_needs_its_columns(self) -> None:
        with tempfile.TemporaryDirectory() as folder:
            (Path(folder) / "x.csv").write_text("a,b\n", encoding="utf-8")
            with self.assertRaises(shaping.ChartError):
                shaping.read_table(Path(folder), "x.csv", ("c",))

    def test_a_model_row_for_an_unknown_milestone_is_an_error(self) -> None:
        with self.assertRaises(shaping.ChartError):
            shaping.model_stacks(MILESTONES, [{"label": "Z9", "model": "m1", "total_tokens": "1"}], shaping.STAGE_ORDER)

    def test_the_axis_label_follows_the_offset(self) -> None:
        self.assertEqual(shaping.LOCAL_LABEL, "UTC\u22127")


@unittest.skipUnless(importlib.util.find_spec("matplotlib"), "matplotlib is not installed")
class DrawingTests(unittest.TestCase):
    """Drawing, run only where matplotlib is installed."""

    def test_small_token_counts_are_not_written_as_zero_millions(self) -> None:
        from tools.doc_charts.plotting import short_tokens

        self.assertEqual([short_tokens(n) for n in (12_000, 345_000_000, 1_500_000_000)], ["12K", "345M", "1.50B"])

    def test_the_committed_numbers_make_five_charts_that_are_2000_pixels_wide(self) -> None:
        from PIL import Image

        data = Path(__file__).resolve().parents[2] / "doc" / "data"
        with tempfile.TemporaryDirectory() as folder:
            self.assertEqual(main(["--data", str(data), "--output", folder]), 0)
            files = sorted(Path(folder).glob("*.png"))
            self.assertEqual(len(files), 5)
            for file in files:
                with Image.open(file) as image:
                    self.assertEqual(image.width, 2000)


if __name__ == "__main__":
    unittest.main()
