"""Tests for the history scan's git walks and command line, on throwaway repositories.

Every secret and personal value in this file and in history_fixture.py is made up for testing, and is joined from parts
at run time. The tests skip when git is not installed.
"""

from __future__ import annotations

import contextlib
import io
import os
import tempfile
import unittest
from pathlib import Path
from unittest import mock

from tools.history_scan import __main__ as command
from tools.history_scan import allowlist, kinds, scan
from tools.tests import history_fixture as fixture

SECRET_WORDS = [*fixture.FAKE_CONTENT.values(), fixture.PERSONAL_LITERAL, fixture.PERSONAL_REGEX_TEXT]


def run_command(*arguments: str, environment: dict[str, str] | None = None) -> tuple[int, str]:
    """Run the command line and return its exit code and everything it printed."""
    buffer = io.StringIO()
    with contextlib.redirect_stdout(buffer), mock.patch.dict(os.environ, environment or {}):
        code = command.main(list(arguments))
    return code, buffer.getvalue()


def by_path(result: scan.ScanResult) -> dict[str, set[str]]:
    """The kinds found, by real path."""
    found: dict[str, set[str]] = {}
    for finding in result.findings:
        found.setdefault(finding.path, set()).add(finding.kind)
    return found


@unittest.skipUnless(fixture.GIT_AVAILABLE, "git is not installed")
class WalkTests(unittest.TestCase):
    """One repository with every case, built once."""

    repo: fixture.FixtureRepo
    personal_file: Path
    commits: dict[str, str]
    result: scan.ScanResult

    @classmethod
    def setUpClass(cls) -> None:
        """Builds the repository and scans it once."""
        cls.repo = fixture.FixtureRepo()
        cls.commits = {}
        files: dict[str, bytes | str | None] = {
            f"{name}.txt": f"value = {value}\n" for name, value in fixture.FAKE_CONTENT.items()
        }
        files.update(
            {
                "match.agentwars": "x",
                "saved.sqlite": "x",
                "cert.pem": "x",
                ".env": "x",
                ".env.example": "x",
                ".claude/settings.local.json": "{}",
                "commander-key.bin": "x",
                "dir with space/é.key": "x",
                "binary.dat": b"\0" + fixture.FAKE_CONTENT["slack-token"].encode(),
                "big.txt": fixture.FAKE_CONTENT["google-api-key"].encode() + b" " * (scan.MAX_READ_BYTES + 10),
                "clean.md": "nothing here\n",
            }
        )
        cls.commits["first"] = cls.repo.commit(files, "Add files")
        cls.commits["added"] = cls.repo.commit({"leak.txt": f"{fixture.FAKE_CONTENT['github-token']}\n"}, "Add a leak")
        cls.repo.commit({"leak.txt": None}, "Remove the leak")
        cls.commits["message"] = cls.repo.commit({"b.md": "b"}, f"Note {fixture.FAKE_CONTENT['aws-access-key']}")
        cls.commits["personal"] = cls.repo.commit(
            {f"{fixture.PERSONAL_LITERAL}.md": "x", "notes.md": f"see {fixture.PERSONAL_REGEX_TEXT}\n"}, "Add personal"
        )
        cls.repo.commit(
            {"c.md": "c"},
            "Author is not read",
            extra_environment={"GIT_AUTHOR_NAME": fixture.PERSONAL_LITERAL, "GIT_AUTHOR_EMAIL": "quux@example.invalid"},
        )
        blob = cls.repo.git("hash-object", "-w", "--stdin", data=b"only a tag holds this blob\n")
        cls.repo.git("tag", "-a", "-m", "holds a blob", "blobtag", blob)
        cls.unattributed = blob
        (cls.repo.root / "clean.md").write_text(f"stashed {fixture.FAKE_CONTENT['openrouter-key']}\n", encoding="utf-8")
        cls.repo.git("stash", "push", "-q", "-m", "keep")

        cls.personal_file = Path(cls.repo.holder.name) / "personal.txt"
        cls.personal_file.write_text(f"{fixture.PERSONAL_LITERAL}\n{fixture.PERSONAL_REGEX_LINE}\n", encoding="utf-8")
        cls.result = scan.scan_repository(
            cls.repo.root, kinds.load_personal_kinds(cls.personal_file), []
        )

    @classmethod
    def tearDownClass(cls) -> None:
        """Removes the repository."""
        cls.repo.close()

    def test_each_content_kind_is_found_in_its_file(self) -> None:
        """A file that holds a made-up secret gives its kind and no other."""
        found = by_path(self.result)
        for name in fixture.FAKE_CONTENT:
            self.assertEqual({name}, found[f"{name}.txt"], name)

    def test_each_path_kind_is_found(self) -> None:
        """Files whose names give them away are found, and the example environment file is not."""
        found = by_path(self.result)
        self.assertEqual({"recording"}, found["match.agentwars"])
        self.assertEqual({"match-database"}, found["saved.sqlite"])
        self.assertEqual({"credential-file"}, found["cert.pem"])
        self.assertEqual({"credential-file"}, found[".env"])
        self.assertNotIn(".env.example", found)
        self.assertEqual({"local-settings"}, found[".claude/settings.local.json"])
        self.assertEqual({"saved-model-key"}, found["commander-key.bin"])

    def test_path_with_a_space_and_a_non_ascii_letter_is_found_whole(self) -> None:
        """A path that git would quote is still read exactly."""
        self.assertEqual({"credential-file"}, by_path(self.result)["dir with space/é.key"])

    def test_deleted_key_is_found_with_the_commit_that_added_it(self) -> None:
        """A key removed in the next commit stays in history and is found."""
        leak = [finding for finding in self.result.findings if finding.path == "leak.txt"]
        self.assertEqual([(self.commits["added"], "github-token")], [(finding.commit, finding.kind) for finding in leak])

    def test_key_in_a_commit_message_is_found(self) -> None:
        """A message is scanned and its path is shown as a message."""
        found = [finding for finding in self.result.findings if finding.path == scan.MESSAGE_PATH]
        self.assertEqual([(self.commits["message"], "aws-access-key")], [(finding.commit, finding.kind) for finding in found])

    def test_binary_and_large_blobs_are_counted_and_not_read(self) -> None:
        """A blob with a NUL byte or over the size limit is not searched."""
        found = by_path(self.result)
        self.assertNotIn("binary.dat", found)
        self.assertNotIn("big.txt", found)
        self.assertGreaterEqual(self.result.blobs_not_read, 2)

    def test_personal_literal_and_regex_are_found_and_a_personal_path_is_withheld(self) -> None:
        """A personal literal in a path is found and printed as withheld."""
        found = by_path(self.result)
        self.assertEqual({"personal"}, found[f"{fixture.PERSONAL_LITERAL}.md"])
        self.assertEqual({"personal"}, found["notes.md"])
        shown = [finding.shown for finding in self.result.findings if finding.path == f"{fixture.PERSONAL_LITERAL}.md"]
        self.assertEqual(1, len(shown))
        self.assertTrue(shown[0].startswith("(path withheld, blob "))

    def test_author_metadata_is_not_a_finding(self) -> None:
        """A commit whose author matches a personal pattern gives no finding for the commit."""
        authored = self.repo.git("log", "--format=%H", "-1", "--author=quux")
        self.assertNotIn(authored, {finding.commit for finding in self.result.findings})

    def test_blob_that_only_a_tag_holds_is_unattributed(self) -> None:
        """A gap in the log's attribution is reported, by the blob's short id."""
        shown = [finding.shown for finding in self.result.findings if finding.kind == kinds.UNATTRIBUTED_KIND]
        self.assertEqual([f"(blob {self.unattributed[:12]})"], shown)

    def test_stash_is_not_read(self) -> None:
        """A key that only the stash holds is not found."""
        self.assertNotIn(fixture.FAKE_CONTENT["openrouter-key"], [f.path for f in self.result.findings])
        self.assertEqual({"openrouter-key.txt"}, {f.path for f in self.result.findings if f.kind == "openrouter-key"})

    def test_allowlist_hides_a_finding_and_a_stale_entry_is_reported(self) -> None:
        """An entry that matches is applied, and one that matches nothing is stale."""
        entries = allowlist.parse_allowlist("github-token\tleak.txt\tmade up\nslack-token\tnothing/*\tmade up\n")
        result = scan.scan_repository(self.repo.root, [], entries)
        self.assertEqual(1, len(result.allowed))
        self.assertEqual(["slack-token"], [entry.kind for entry in result.stale])
        self.assertFalse([finding for finding in result.findings if finding.path == "leak.txt"])

    def test_report_and_output_never_print_matched_text(self) -> None:
        """The report and the command's output hold none of the planted text."""
        report = "\n".join(scan.format_report(self.result))
        code, output = run_command("--repo", str(self.repo.root), "--personal", str(self.personal_file))
        self.assertEqual(1, code)
        for text in (report, output):
            self.assertIn("github-token", text)
            for word in SECRET_WORDS:
                self.assertNotIn(word, text)
                self.assertNotIn(word.lower(), text.lower())

    def test_repository_environment_of_the_caller_is_not_followed(self) -> None:
        """A GIT_DIR in the caller's environment does not redirect the scan."""
        other = fixture.FixtureRepo()
        self.addCleanup(other.close)
        other.commit({"o.md": "x"}, "Other")
        code, output = run_command(
            "--repo", str(self.repo.root), "--personal", str(self.personal_file), environment={"GIT_DIR": str(other.root / ".git")}
        )
        self.assertEqual(1, code)
        self.assertIn("github-token", output)


@unittest.skipUnless(fixture.GIT_AVAILABLE, "git is not installed")
class TagMessageTests(unittest.TestCase):
    """An annotated tag's message is scanned, and a lightweight tag adds nothing."""

    def test_key_in_an_annotated_tag_message_is_found_and_not_printed(self) -> None:
        repo = fixture.FixtureRepo()
        self.addCleanup(repo.close)
        repo.commit({"a.md": "clean\n"}, "Clean")
        repo.git("tag", "light")
        repo.git("tag", "-a", "v0", "-m", f"Release {fixture.FAKE_CONTENT['aws-access-key']}")
        result = scan.scan_repository(repo.root, [], [])
        found = [(finding.path, finding.kind) for finding in result.findings]
        self.assertEqual([(scan.TAG_MESSAGE_PATH, "aws-access-key")], found)
        self.assertNotIn(fixture.FAKE_CONTENT["aws-access-key"], "\n".join(scan.format_report(result)))


@unittest.skipUnless(fixture.GIT_AVAILABLE, "git is not installed")
class CommandTests(unittest.TestCase):
    """The refusals and the clean run."""

    def make_repo(self) -> fixture.FixtureRepo:
        """A repository with one clean commit."""
        repo = fixture.FixtureRepo()
        self.addCleanup(repo.close)
        repo.commit({"a.md": "clean\n"}, "Clean")
        return repo

    def test_clean_repository_without_a_personal_file_exits_with_0_and_says_so(self) -> None:
        """No finding, no personal file: exit 0 and a notice that personal data was not checked."""
        repo = self.make_repo()
        with mock.patch.dict(os.environ):
            os.environ.pop(command.PERSONAL_ENVIRONMENT_VARIABLE, None)
            code, output = run_command("--repo", str(repo.root))
        self.assertEqual(0, code)
        self.assertIn("Personal data was not checked", output)

    def test_tracked_personal_file_is_refused(self) -> None:
        """A personal file that git tracks exits with 2."""
        repo = self.make_repo()
        repo.commit({"personal.txt": fixture.PERSONAL_LITERAL}, "Track it")
        code, output = run_command("--repo", str(repo.root), "--personal", str(repo.root / "personal.txt"))
        self.assertEqual(2, code)
        self.assertNotIn(fixture.PERSONAL_LITERAL, output)

    def test_bad_regex_line_is_refused_by_its_number_only(self) -> None:
        """The refusal names the line and none of its text."""
        repo = self.make_repo()
        bad = Path(tempfile.mkdtemp(dir=repo.holder.name)) / "personal.txt"
        bad.write_text("fine\nre:" + "(broken-" + "pattern\n", encoding="utf-8")
        code, output = run_command("--repo", str(repo.root), "--personal", str(bad))
        self.assertEqual(2, code)
        self.assertIn("Line 2", output)
        self.assertNotIn("broken-pattern", output)

    def test_personal_file_that_is_not_utf_8_is_refused(self) -> None:
        """A UTF-16 file, as Windows PowerShell can write it, exits with 2 instead of matching nothing."""
        repo = self.make_repo()
        utf16 = Path(tempfile.mkdtemp(dir=repo.holder.name)) / "personal.txt"
        utf16.write_bytes(f"{fixture.PERSONAL_LITERAL}\n".encode("utf-16"))
        code, output = run_command("--repo", str(repo.root), "--personal", str(utf16))
        self.assertEqual(2, code)
        self.assertIn("not UTF-8", output)
        self.assertNotIn(fixture.PERSONAL_LITERAL, output)

    def test_unexpected_error_prints_only_its_type(self) -> None:
        """An exception's own text may hold scanned data, so only its type is printed."""
        repo = self.make_repo()
        with mock.patch.object(command, "scan_repository", side_effect=RuntimeError(fixture.PERSONAL_LITERAL)):
            code, output = run_command("--repo", str(repo.root))
        self.assertEqual(2, code)
        self.assertIn("RuntimeError", output)
        self.assertNotIn(fixture.PERSONAL_LITERAL, output)

    def test_allowlist_entry_without_a_reason_is_refused(self) -> None:
        """A bad allowlist exits with 2 and names the line."""
        repo = self.make_repo()
        bad = Path(repo.holder.name) / "allowed.tsv"
        bad.write_text("slack-token\tx\t\n", encoding="utf-8")
        code, output = run_command("--repo", str(repo.root), "--allowlist", str(bad))
        self.assertEqual(2, code)
        self.assertIn("Line 1", output)


if __name__ == "__main__":
    unittest.main()
