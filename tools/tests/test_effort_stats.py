"""Tests of the effort numbers tool, on made-up transcripts, pull requests and categories."""

from __future__ import annotations

import unittest

from tools.effort_stats.timing import counted_ms, stretches
from tools.tests.effort_fixture import SENTINEL, EffortCase, call, iso, note, pull_request

STAGE, DOMAIN = "Stage A", "Domain A"
ALPHA = "feature/alpha"
BETA = "feature/beta"


class TimingTests(unittest.TestCase):
    """The gap rule on plain numbers."""

    def test_a_gap_of_exactly_two_hours_counts_and_a_longer_one_does_not(self) -> None:
        hour = 3_600_000
        self.assertEqual(counted_ms([0, 2 * hour]), 2 * hour)
        self.assertEqual(counted_ms([0, 2 * hour + 1]), 0)
        self.assertEqual(stretches([0, hour, 5 * hour, 6 * hour]), [(0, hour), (5 * hour, 6 * hour)])

    def test_one_moment_gives_no_time(self) -> None:
        self.assertEqual(counted_ms([5]), 0)
        self.assertEqual(stretches([]), [])


class MilestoneTests(EffortCase):
    """Rows, tokens and time of milestones."""

    def run_alpha(self, lines: list[dict], commits: list[float], merged: float, extra: list[str] | None = None) -> tuple[int, str, str]:
        self.write_lines(self.port, "a.jsonl", lines)
        categories = self.categories([(ALPHA, "", "A1", STAGE, DOMAIN)])
        return self.run_tool([pull_request(1, ALPHA, commits, merged)], categories, extra)

    def test_repeated_calls_count_once_and_only_the_four_kinds_are_added(self) -> None:
        code, _, _ = self.run_alpha([call(1, ALPHA, "m1", "r1"), call(1, ALPHA, "m1", "r1"), call(2, ALPHA, "m2", "r2")], [0, 1], 3)
        self.assertEqual(code, 0)
        row = self.table("effort-by-milestone.csv")[0]
        self.assertEqual((row["calls"], row["input_tokens"], row["output_tokens"]), ("2", "2", "4"))
        self.assertEqual((row["cache_write_tokens"], row["cache_read_tokens"], row["total_tokens"]), ("6", "8", "20"))

    def test_models_are_summed_and_synthetic_calls_are_left_out_of_the_model_file(self) -> None:
        lines = [call(1, ALPHA, "m1", "r1"), call(1.5, ALPHA, "m2", "r2", model="model-b"), call(2, ALPHA, "m3", "r3", model="<synthetic>", tokens=(0, 0, 0, 0))]
        self.run_alpha(lines, [0], 3)
        models = {row["model"]: row for row in self.table("effort-by-model.csv")}
        self.assertEqual(set(models), {"model-a", "model-b"})
        self.assertEqual(models["model-b"]["total_tokens"], "10")
        self.assertEqual(self.table("effort-by-milestone.csv")[0]["calls"], "3")

    def test_planning_runs_from_the_first_entry_to_the_first_commit(self) -> None:
        self.run_alpha([note(-3, ALPHA), note(-2, ALPHA), note(-1, ALPHA)], [0, 1], 2)
        row = self.table("effort-by-milestone.csv")[0]
        self.assertEqual((row["planning_hours"], row["planning_span_hours"], row["build_hours"], row["hours"]), ("3.00", "3.00", "2.00", "5.00"))
        self.assertEqual(row["planning_start_utc"], iso(-3))

    def test_planning_is_zero_when_the_transcripts_start_after_the_first_commit(self) -> None:
        self.run_alpha([note(1, ALPHA)], [0], 2)
        row = self.table("effort-by-milestone.csv")[0]
        self.assertEqual((row["planning_hours"], row["planning_span_hours"], row["planning_start_utc"]), ("0.00", "0.00", ""))

    def test_idle_gaps_are_left_out_of_planning_and_build_but_kept_in_the_spans(self) -> None:
        lines = [note(-10, ALPHA), note(-9, ALPHA), note(-1, ALPHA), note(5, ALPHA)]
        self.run_alpha(lines, [0, 1], 6)
        row = self.table("effort-by-milestone.csv")[0]
        self.assertEqual((row["planning_hours"], row["planning_span_hours"]), ("2.00", "10.00"))
        self.assertEqual((row["build_hours"], row["build_span_hours"]), ("2.00", "6.00"))
        self.assertEqual(self.summary()["summed_span_hours"], "16.00")

    def test_a_gap_of_exactly_two_hours_counts_in_the_build_window(self) -> None:
        self.run_alpha([], [0], 2)
        self.assertEqual(self.table("effort-by-milestone.csv")[0]["build_hours"], "2.00")

    def test_the_activity_file_lists_each_counted_stretch(self) -> None:
        self.run_alpha([note(-1.5, ALPHA), note(-1, ALPHA)], [0, 1], 9)
        rows = self.table("effort-activity.csv")
        self.assertEqual([(r["label"], r["start_utc"], r["end_utc"], r["kind"]) for r in rows], [
            ("A1", iso(-1.5), iso(0), "planning"), ("A1", iso(0), iso(1), "build"),
        ])

    def test_aliases_count_for_their_row(self) -> None:
        self.write_lines(self.port, "a.jsonl", [call(1, "feature/alpha-old", "m1", "r1")])
        categories = self.categories([(ALPHA, "feature/alpha-old", "A1", STAGE, DOMAIN)])
        self.run_tool([pull_request(1, ALPHA, [0], 3)], categories)
        self.assertEqual(self.table("effort-by-milestone.csv")[0]["calls"], "1")

    def test_a_commit_list_of_100_is_refused_with_its_number(self) -> None:
        code, _, err = self.run_alpha([], [0] * 100, 3)
        self.assertEqual(code, 1)
        self.assertIn("PR 1", err)

    def test_nothing_after_the_last_merge_counts(self) -> None:
        self.run_alpha([call(1, ALPHA, "m1", "r1"), call(5, ALPHA, "m2", "r2"), note(6, ALPHA)], [0], 3)
        row = self.table("effort-by-milestone.csv")[0]
        self.assertEqual((row["calls"], row["build_hours"]), ("1", "3.00"))
        self.assertEqual(self.summary()["after_cutoff_calls"], "1")


class UnmergedBranchTests(EffortCase):
    """A branch that is not merged yet, whose entry has a null number."""

    def run_both(self, beta: dict) -> tuple[int, str, str]:
        self.write_lines(self.port, "a.jsonl", [call(1, ALPHA, "m1", "r1"), call(5, BETA, "m2", "r2"), call(9, BETA, "m3", "r3")])
        categories = self.categories([(ALPHA, "", "A1", STAGE, DOMAIN), (BETA, "", "B1", STAGE, DOMAIN)])
        return self.run_tool([pull_request(7, ALPHA, [0], 3), beta], categories)

    def test_its_hours_and_tokens_count_to_its_moment_and_it_has_no_number(self) -> None:
        code, _, _ = self.run_both(pull_request(None, BETA, [4], 6))
        self.assertEqual(code, 0)
        row = next(r for r in self.table("effort-by-milestone.csv") if r["label"] == "B1")
        self.assertEqual((row["pr"], row["calls"], row["build_hours"]), ("", "1", "2.00"))
        self.assertEqual((self.summary()["last_pr"], self.summary()["after_cutoff_calls"]), ("7", "1"))

    def test_an_entry_with_no_number_key_is_refused(self) -> None:
        entry = pull_request(None, BETA, [4], 6)
        del entry["number"]
        code, _, err = self.run_both(entry)
        self.assertEqual(code, 1)
        self.assertIn("lacks a number", err)


class TwoMilestoneTests(EffortCase):
    """Rows next to each other: overlap, unattributed, leave-out and errors."""

    def setUp(self) -> None:
        super().setUp()
        self.categories_file = self.categories([(ALPHA, "", "A1", STAGE, DOMAIN), (BETA, "", "B1", STAGE, DOMAIN)])
        self.prs = [pull_request(1, ALPHA, [0, 1, 2, 3], 4), pull_request(2, BETA, [2, 3, 4, 5], 6)]

    def test_summed_hours_can_exceed_the_calendar_span_when_sessions_overlap(self) -> None:
        self.run_tool(self.prs, self.categories_file)
        summary = self.summary()
        self.assertEqual((summary["summed_hours"], summary["calendar_hours"], summary["last_pr"]), ("8.00", "6.00", "2"))
        self.assertEqual(summary["calendar_start_utc"], iso(0))
        # The two rows overlap from hour 2 to hour 4, which the wall-clock figure counts once.
        self.assertEqual(summary["active_hours"], "6.00")

    def test_calls_on_main_go_to_the_unattributed_row_and_count_in_the_totals(self) -> None:
        self.write_lines(self.port, "a.jsonl", [call(1, "main", "m1", "r1"), call(1, "", "m2", "r2"), call(1, "HEAD", "m3", "r3"), call(1, ALPHA, "m4", "r4")])
        self.run_tool(self.prs, self.categories_file)
        rows = {r["label"]: r for r in self.table("effort-by-milestone.csv")}
        self.assertEqual((rows["Unattributed"]["calls"], rows["A1"]["calls"]), ("3", "1"))
        self.assertEqual(self.summary()["calls"], "4")
        self.assertEqual(list(rows)[-1], "Unattributed")

    def test_an_unknown_branch_is_an_error_that_names_it_and_its_tokens(self) -> None:
        self.write_lines(self.port, "a.jsonl", [call(1, "feature/gamma", "m1", "r1")])
        code, _, err = self.run_tool(self.prs, self.categories_file)
        self.assertEqual(code, 1)
        self.assertIn("feature/gamma", err)
        self.assertIn("10 tokens", err)

    def test_a_left_out_branch_counts_nowhere_and_is_reported(self) -> None:
        self.write_lines(self.port, "a.jsonl", [call(1, "feature/gamma", "m1", "r1"), call(2, "feature/gamma", "m2", "r2")])
        code, out, _ = self.run_tool(self.prs, self.categories_file, ["--leave-out", "feature/gamma"])
        self.assertEqual(code, 0)
        summary = self.summary()
        self.assertEqual((summary["left_out_calls"], summary["left_out_tokens"], summary["calls"]), ("2", "20", "0"))
        self.assertIn("left out 2 calls", out)

    def test_a_left_out_branch_with_a_merged_pr_is_an_error(self) -> None:
        code, _, err = self.run_tool(self.prs, self.categories_file, ["--leave-out", ALPHA])
        self.assertEqual(code, 1)
        self.assertIn("PR 1", err)

    def test_a_left_out_alias_of_a_category_row_is_an_error(self) -> None:
        categories = self.categories([(ALPHA, "feature/alpha-2", "A1", STAGE, DOMAIN), (BETA, "", "B1", STAGE, DOMAIN)])
        code, _, err = self.run_tool(self.prs, categories, ["--leave-out", "feature/alpha-2"])
        self.assertEqual(code, 1)
        self.assertIn("A1", err)

    def test_two_merged_prs_on_one_branch_are_an_error(self) -> None:
        code, _, err = self.run_tool([*self.prs, pull_request(3, ALPHA, [7], 8)], self.categories_file)
        self.assertEqual(code, 1)
        self.assertIn("PRs 1 and 3", err)

    def test_an_empty_list_a_pr_with_no_commit_and_a_bad_first_commit_are_errors(self) -> None:
        cases = [([], None), ([pull_request(1, ALPHA, [], 4)], None), (self.prs, ["--first-commit", "not a time"])]
        for prs, extra in cases:
            with self.subTest(prs=len(prs), extra=extra):
                code, _, err = self.run_tool(prs, self.categories_file, extra)
                self.assertEqual(code, 1)
                self.assertTrue(err.startswith("effort_stats: "))

    def test_a_call_in_two_transcript_folders_counts_once(self) -> None:
        other = self.root / "other"
        other.mkdir()
        self.write_lines(self.port, "a.jsonl", [call(1, ALPHA, "m1", "r1")])
        self.write_lines(other, "b.jsonl", [call(1, ALPHA, "m1", "r1"), call(2, ALPHA, "m2", "r2")])
        code, _, _ = self.run_tool(self.prs, self.categories_file, ["--transcripts", str(other)])
        self.assertEqual(code, 0)
        self.assertEqual(self.summary()["calls"], "2")

    def test_a_category_row_with_no_pr_and_no_entries_is_an_error(self) -> None:
        categories = self.categories([(ALPHA, "", "A1", STAGE, DOMAIN), ("feature/ghost", "", "G1", STAGE, DOMAIN)])
        code, _, err = self.run_tool(self.prs[:1], categories)
        self.assertEqual(code, 1)
        self.assertIn("G1", err)

    def test_rows_follow_merge_order(self) -> None:
        prs = [pull_request(2, BETA, [2], 3), pull_request(1, ALPHA, [0], 9)]
        self.run_tool(prs, self.categories_file)
        self.assertEqual([r["label"] for r in self.table("effort-by-milestone.csv")], ["B1", "A1", "Unattributed"])


class ReferenceTests(EffortCase):
    """The reference clone's row."""

    def test_only_entries_from_the_first_commit_to_the_last_merge_count_and_the_gap_rule_applies(self) -> None:
        lines = [call(-5, "main", "m0", "r0"), call(1, "main", "m1", "r1"), note(2, "main"), note(3, "x"), note(9, "main"), note(10, "main"), call(30, "main", "m2", "r2")]
        self.write_lines(self.reference, "r.jsonl", lines)
        categories = self.categories([("@reference", "", "R1", STAGE, DOMAIN), (ALPHA, "", "A1", STAGE, DOMAIN)])
        code, _, _ = self.run_tool([pull_request(1, ALPHA, [0], 20)], categories, reference=True)
        self.assertEqual(code, 0)
        rows = {r["label"]: r for r in self.table("effort-by-milestone.csv")}
        self.assertEqual((rows["R1"]["build_hours"], rows["R1"]["build_span_hours"], rows["R1"]["calls"]), ("3.00", "9.00", "1"))
        self.assertEqual(self.table("effort-by-milestone.csv")[0]["label"], "R1")


class OutputTests(EffortCase):
    """The format of the files and what never reaches them."""

    def test_files_use_lf_endings_and_dot_decimals_and_hold_no_path_or_message_text(self) -> None:
        self.write_lines(self.port, "a.jsonl", [call(-1, ALPHA, "m1", "r1"), note(1, ALPHA)])
        categories = self.categories([(ALPHA, "", "A1", STAGE, DOMAIN)])
        code, out, err = self.run_tool([pull_request(1, ALPHA, [0], 2)], categories)
        self.assertEqual(code, 0)
        shown = [out, err]
        for name in ("effort-by-milestone.csv", "effort-by-model.csv", "effort-activity.csv", "effort-summary.csv"):
            data = (self.output / name).read_bytes()
            self.assertNotIn(b"\r", data)
            shown.append(data.decode("utf-8"))
        everything = "\n".join(shown)
        self.assertIn("1.00", everything)
        for forbidden in (SENTINEL, str(self.root), self.root.name, ".jsonl"):
            self.assertNotIn(forbidden, everything)

    def test_an_error_names_no_path(self) -> None:
        categories = self.categories([(ALPHA, "", "A1", STAGE, DOMAIN)])
        self.reference.rmdir()
        code, _, err = self.run_tool([pull_request(1, ALPHA, [0], 2)], categories, reference=True)
        self.assertEqual(code, 1)
        self.assertNotIn(self.root.name, err)


if __name__ == "__main__":
    unittest.main()
