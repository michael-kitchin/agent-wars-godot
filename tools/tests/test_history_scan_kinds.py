"""Tests for the kinds, the allowlist and the personal patterns of tools.history_scan.

Every secret and personal value in this file and in history_fixture.py is made up for testing, and is joined from parts
at run time so that no file of the repository matches a kind.
"""

from __future__ import annotations

import tempfile
import unittest
from pathlib import Path

from tools.history_scan import allowlist, kinds
from tools.tests import history_fixture as fixture

SCAN_DIR = Path(__file__).resolve().parents[1] / "history_scan"
TESTS_DIR = Path(__file__).resolve().parent


def content_matches(text: str) -> set[str]:
    """The names of the content kinds found in a text."""
    return {kind.name for kind in kinds.CONTENT_KINDS if kind.pattern.search(text.encode("utf-8"))}


def path_matches(path: str) -> set[str]:
    """The names of the path kinds that a path matches."""
    return {kind.name for kind in kinds.PATH_KINDS if kind.pattern.search(path)}


class ContentKindTests(unittest.TestCase):
    """Each content kind finds its own made-up value and no other kind's."""

    def test_each_kind_finds_exactly_itself(self) -> None:
        """A made-up value matches only its own kind."""
        for name, value in fixture.FAKE_CONTENT.items():
            with self.subTest(kind=name):
                self.assertEqual({name}, content_matches(f"key = {value}\n"))

    def test_ordinary_text_matches_nothing(self) -> None:
        """Short or generic text is not a secret."""
        for text in (
            "the desk-lamp is risk-averse",
            "see C:" + "\\" + "Us" + "ers" + "\\Public\\Documents",
            "/ho" + "me/runner/work",
            "sk" + "-short",
            "AK" + "IA" + "TOOSHORT",
            "Account" + "Key=",
        ):
            with self.subTest(text=text):
                self.assertEqual(set(), content_matches(text))

    def test_path_kinds(self) -> None:
        """Each path kind matches its files, and an example environment file is not one."""
        expected = {
            "recording": ["a/match.agentwars", "M.AGENTWARS"],
            "match-database": ["x.sqlite", "x.sqlite3", "dir/x.db"],
            "credential-file": ["a.pfx", "a.p12", "a.pem", "a.key", "a.keystore", "id_rsa", "id_rsa.pub", ".env", ".env.local", "d/credentials.json"],
            "local-settings": [".claude/settings.local.json", "appsettings.dev.local.json"],
            "saved-model-key": ["commander-key.bin", "sub/commander-key.bin"],
        }
        for name, paths in expected.items():
            for path in paths:
                with self.subTest(kind=name, path=path):
                    self.assertIn(name, path_matches(path))
        for path in (".env.example", "README.md", "src/environment.cs", "keys.md"):
            with self.subTest(path=path):
                self.assertEqual(set(), path_matches(path))

    def test_kinds_do_not_match_their_own_source(self) -> None:
        """No kind matches the scan's source, its tests or its fixture, so the repository passes its own scan."""
        files = [*SCAN_DIR.glob("*.py"), *TESTS_DIR.glob("test_history_scan*.py"), TESTS_DIR / "history_fixture.py"]
        self.assertGreaterEqual(len(files), 8)
        for file in files:
            with self.subTest(file=file.name):
                self.assertEqual(set(), content_matches(file.read_text(encoding="utf-8")))
                self.assertEqual(set(), path_matches(file.relative_to(SCAN_DIR.parents[1]).as_posix()))


class AllowlistTests(unittest.TestCase):
    """The reviewed list of made-up findings."""

    def test_entry_matches_kind_and_path_glob(self) -> None:
        """An entry allows only its kind, and only paths its glob matches."""
        entries = allowlist.parse_allowlist("# note\n\nopenai-key\ttests/*.cs\tmade up\n")
        self.assertEqual(1, len(entries))
        self.assertTrue(entries[0].allows("openai-key", "tests/a.cs", "a" * 40))
        self.assertFalse(entries[0].allows("openai-key", "src/a.cs", "a" * 40))
        self.assertFalse(entries[0].allows("slack-token", "tests/a.cs", "a" * 40))

    def test_entry_with_commits_allows_only_their_findings(self) -> None:
        """An entry limited to commits allows a finding of those commits and not a new one in the same path."""
        entries = allowlist.parse_allowlist("openai-key\ttests/a.cs\tmade up\t1234567, abcdef0123ab\n")
        self.assertEqual(("1234567", "abcdef0123ab"), entries[0].commits)
        self.assertTrue(entries[0].allows("openai-key", "tests/a.cs", "1234567" + "0" * 33))
        self.assertTrue(entries[0].allows("openai-key", "tests/a.cs", "abcdef0123ab" + "0" * 28))
        self.assertFalse(entries[0].allows("openai-key", "tests/a.cs", "7654321" + "0" * 33))

    def test_entry_with_a_bad_commit_is_refused(self) -> None:
        """A commit that is too short, not hexadecimal or empty is an error that names the line."""
        for commits in ("123456", "ABCDEF0", "xyz1234", "1234567,"):
            with self.subTest(commits=commits), self.assertRaises(allowlist.AllowlistError) as caught:
                allowlist.parse_allowlist(f"a\tb\treason\t{commits}\n")
            self.assertEqual(1, caught.exception.line_number)

    def test_entry_without_a_reason_is_refused_with_its_line_number(self) -> None:
        """A missing reason, empty or absent, is an error that names the line."""
        for text in ("a\tb\t\n", "a\tb\n"):
            with self.subTest(text=text), self.assertRaises(allowlist.AllowlistError) as caught:
                allowlist.parse_allowlist("# c\n" + text)
            self.assertEqual(2, caught.exception.line_number)

    def test_missing_file_means_no_entries(self) -> None:
        """No allowlist file allows nothing."""
        self.assertEqual([], allowlist.load_allowlist(Path(tempfile.gettempdir()) / "no-such-allowlist.tsv"))

    def test_the_committed_allowlist_is_valid_and_every_entry_has_a_reason(self) -> None:
        """The file in the repository parses."""
        for entry in allowlist.load_allowlist():
            self.assertTrue(entry.reason)


class PersonalPatternTests(unittest.TestCase):
    """The owner's private patterns."""

    def write(self, text: str) -> Path:
        """Writes a personal patterns file in a temporary folder."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        path = Path(holder.name) / "personal.txt"
        path.write_text(text, encoding="utf-8")
        return path

    def test_literal_matches_without_regard_to_case_and_regex_matches(self) -> None:
        """Plain lines are literals, and re: lines are regular expressions."""
        loaded = kinds.load_personal_kinds(self.write(f"# comment\n\n{fixture.PERSONAL_LITERAL}\n{fixture.PERSONAL_REGEX_LINE}\n"))
        self.assertEqual(2, len(loaded))
        self.assertTrue(loaded[0].pattern.search(fixture.PERSONAL_LITERAL.upper().encode()))
        self.assertTrue(loaded[1].pattern.search(fixture.PERSONAL_REGEX_TEXT.encode()))
        self.assertFalse(loaded[1].pattern.search(b"quux-id-none"))

    def test_bad_regex_and_empty_match_are_refused_by_line_number(self) -> None:
        """The error holds the line number and none of the line's text."""
        for line in ("re:" + "(unclosed", "re:" + "x*"):
            with self.subTest(line=line), self.assertRaises(kinds.PersonalPatternError) as caught:
                kinds.load_personal_kinds(self.write(f"fine\n{line}\n"))
            self.assertEqual(2, caught.exception.line_number)
            self.assertNotIn("unclosed", str(caught.exception))

    def test_byte_order_mark_does_not_hide_the_first_pattern(self) -> None:
        """A file saved as UTF-8 with a byte order mark still matches its first line."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        path = Path(holder.name) / "personal.txt"
        path.write_text(f"{fixture.PERSONAL_LITERAL}\n", encoding="utf-8-sig")
        loaded = kinds.load_personal_kinds(path)
        self.assertEqual(1, len(loaded))
        self.assertTrue(loaded[0].pattern.search(fixture.PERSONAL_LITERAL.encode()))

    def test_no_file_means_no_patterns(self) -> None:
        """None gives an empty list."""
        self.assertEqual([], kinds.load_personal_kinds(None))


if __name__ == "__main__":
    unittest.main()
