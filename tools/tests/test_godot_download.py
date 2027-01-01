"""Tests for tools.godot_download. Nothing here uses the network: ``download`` is replaced."""

from __future__ import annotations

import hashlib
import re
import tempfile
import unittest
import zipfile
from pathlib import Path
from unittest import mock

from tools import godot_download as godot

TOP = f"Godot_v{godot.GODOT_VERSION}_mono_win64"


def make_zip(path: Path, members: dict[str, bytes]) -> Path:
    """Writes a zip with the given members and returns it."""
    with zipfile.ZipFile(path, "w") as archive:
        for name, data in members.items():
            archive.writestr(name, data)
    return path


def editor_members(consoles: int = 1) -> dict[str, bytes]:
    """The members of a fake editor zip with the real top folder."""
    members = {f"{TOP}/Godot_v4.8-stable_mono_win64.exe": b"x", f"{TOP}/GodotSharp/a.dll": b"x"}
    for index in range(consoles):
        members[f"{TOP}/Godot_{index}_console.exe"] = b"x"
    return members


def template_members(version: str = godot.TEMPLATE_VERSION) -> dict[str, bytes]:
    """The members of a fake templates archive."""
    return {"templates/version.txt": f"{version}\n".encode(), "templates/windows_release_x86_64.exe": b"x"}


class Base(unittest.TestCase):
    """A temporary folder for each test."""

    def folder(self) -> Path:
        """A new empty temporary folder."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        return Path(holder.name)


class VerifyTests(Base):
    """The pinned sums."""

    def test_matching_and_mismatched_sums(self) -> None:
        """A file passes with its own sum and fails with another."""
        path = self.folder() / "f.bin"
        path.write_bytes(b"data")
        self.assertIsNone(godot.verify_sha512(path, hashlib.sha512(b"data").hexdigest()))
        self.assertIsNotNone(godot.verify_sha512(path, hashlib.sha512(b"other").hexdigest()))

    def test_pinned_sums_have_the_right_shape(self) -> None:
        """Two sums of 128 hex characters, for the two files."""
        self.assertEqual({godot.EDITOR_FILE, godot.TEMPLATES_FILE}, set(godot.PINNED_SHA512))
        for value in godot.PINNED_SHA512.values():
            self.assertRegex(value, r"^[0-9a-f]{128}$")


class ExtractTests(Base):
    """Safe unpacking."""

    def test_zip_slip_members_are_refused_before_writing(self) -> None:
        """Absolute, drive and parent-folder names are refused."""
        for name in ("../evil.txt", "a/../../evil.txt", "/abs.txt", "C:/abs.txt", "..\\evil.txt"):
            with self.subTest(name=name):
                base = self.folder()
                archive = make_zip(base / "z.zip", {"ok.txt": b"x", name: b"x"})
                with self.assertRaises(ValueError):
                    godot.safe_extract(archive, base / "out")
                self.assertFalse((base / "out").exists())

    def test_one_console_program_is_found_and_none_or_two_are_refused(self) -> None:
        """The console program is found below the top folder."""
        for count, ok in ((1, True), (0, False), (2, False)):
            with self.subTest(count=count):
                base = self.folder()
                godot.safe_extract(make_zip(base / "e.zip", editor_members(count)), base / "out")
                if ok:
                    self.assertEqual(f"{TOP}", godot.find_console_program(base / "out").parent.name)
                else:
                    with self.assertRaises(ValueError):
                        godot.find_console_program(base / "out")


class TemplateTests(Base):
    """Where the templates go."""

    def test_templates_go_beside_the_editor_with_the_marker(self) -> None:
        """The marker file and the versioned folder appear next to the console program."""
        base = self.folder()
        editor = base / "editor" / TOP
        editor.mkdir(parents=True)
        target = godot.install_templates(make_zip(base / "t.tpz", template_members()), editor)
        self.assertEqual(editor / "editor_data" / "export_templates" / "4.8.stable.mono", target)
        self.assertTrue((target / "windows_release_x86_64.exe").is_file())
        self.assertTrue((editor / "_sc_").is_file())
        self.assertEqual(0, (editor / "_sc_").stat().st_size)

    def test_wrong_version_is_refused(self) -> None:
        """Templates for another version fail."""
        base = self.folder()
        with self.assertRaises(ValueError):
            godot.install_templates(make_zip(base / "t.tpz", template_members("4.7.2.stable.mono")), base)


class DestinationTests(Base):
    """Where a download may go."""

    def test_inside_the_repository_and_non_empty_are_refused_and_a_new_folder_is_fine(self) -> None:
        """Only an empty or new folder outside the repository passes."""
        self.assertIsNotNone(godot.check_destination(godot.REPO_ROOT / "dist" / "godot"))
        full = self.folder()
        (full / "x").write_text("x", encoding="utf-8")
        self.assertIsNotNone(godot.check_destination(full))
        self.assertIsNone(godot.check_destination(self.folder()))
        self.assertIsNone(godot.check_destination(self.folder() / "not-yet"))


class FetchTests(Base):
    """The whole job, with the network replaced."""

    def fake_download(self, editor: bytes, templates: bytes) -> mock._patch:  # type: ignore[type-arg]
        """Replaces ``download`` and the pinned sums so that the fake files pass."""
        files = {godot.EDITOR_FILE: editor, godot.TEMPLATES_FILE: templates}

        def write(url: str, path: Path) -> None:
            path.write_bytes(files[url.rsplit("/", 1)[1]])

        pins = {name: hashlib.sha512(data).hexdigest() for name, data in files.items()}
        stack = mock.patch.object(godot, "download", side_effect=write)
        stack.start()
        self.addCleanup(stack.stop)
        patch = mock.patch.dict(godot.PINNED_SHA512, pins)
        patch.start()
        self.addCleanup(patch.stop)
        return stack

    def archives(self) -> tuple[bytes, bytes]:
        """A fake editor zip and a fake templates archive as bytes."""
        base = self.folder()
        return make_zip(base / "e.zip", editor_members()).read_bytes(), make_zip(base / "t.tpz", template_members()).read_bytes()

    def test_whole_job_writes_marker_templates_and_the_github_env_line(self) -> None:
        """The console program is returned, the downloads are removed and GODOT_PATH is appended."""
        self.fake_download(*self.archives())
        dest = self.folder() / "godot"
        console = godot.fetch_and_install(dest)
        self.assertEqual(TOP, console.parent.name)
        self.assertTrue((console.parent / "_sc_").is_file())
        self.assertFalse((dest / godot.DOWNLOAD_FOLDER).exists())
        env = self.folder() / "env.txt"
        godot.append_github_env(console, env)
        self.assertEqual(f"GODOT_PATH={console}\n", env.read_text(encoding="utf-8"))

    def test_mismatched_sum_stops_before_extracting(self) -> None:
        """A download that differs from its pin is refused and nothing is unpacked."""
        self.fake_download(*self.archives())
        with mock.patch.dict(godot.PINNED_SHA512, {godot.EDITOR_FILE: "0" * 128}):
            dest = self.folder() / "godot"
            with self.assertRaises(ValueError):
                godot.fetch_and_install(dest)
            self.assertFalse((dest / "editor").exists())

    def test_download_retries_and_restarts_the_file(self) -> None:
        """A failed attempt is retried up to three times, and the last failure is raised."""
        path = self.folder() / "f.bin"
        with mock.patch.object(godot.urllib.request, "urlopen", side_effect=OSError("x")) as opener, mock.patch.object(
            godot.time, "sleep"
        ) as sleeper:
            with self.assertRaises(OSError):
                godot.download("https://example.invalid/f", path)
        self.assertEqual(godot.DOWNLOAD_ATTEMPTS, opener.call_count)
        self.assertEqual(godot.DOWNLOAD_ATTEMPTS - 1, sleeper.call_count)
        self.assertFalse(path.exists())

    def test_download_retries_a_connection_that_closes_early(self) -> None:
        """A short read is not an OSError, and is retried all the same."""
        path = self.folder() / "f.bin"
        failure = godot.http.client.IncompleteRead(b"")
        with mock.patch.object(godot.urllib.request, "urlopen", side_effect=failure) as opener, mock.patch.object(
            godot.time, "sleep"
        ):
            with self.assertRaises(godot.http.client.IncompleteRead):
                godot.download("https://example.invalid/f", path)
        self.assertEqual(godot.DOWNLOAD_ATTEMPTS, opener.call_count)
        self.assertFalse(path.exists())


class ProjectVersionTests(unittest.TestCase):
    """The constants against the project."""

    def test_version_constant_matches_the_projects_godot_sdk(self) -> None:
        """Raising Godot in the project fails here until the download tool and its sums change too."""
        project = (godot.REPO_ROOT / "AgentWars.Godot" / "AgentWars.Godot.csproj").read_text(encoding="utf-8")
        match = re.search(r"Godot\.NET\.Sdk/(?P<version>[^\s\"]+)", project)
        self.assertIsNotNone(match)
        assert match is not None
        # The engine's releases leave a zero patch out of their names (4.8), and the NuGet package keeps it (4.8.0).
        engine = re.sub(r"^(\d+\.\d+)\.0$", r"\1", match.group("version"))
        self.assertEqual(godot.GODOT_VERSION, f"{engine}-stable")
        self.assertEqual(f"{engine}.stable.mono", godot.TEMPLATE_VERSION)


if __name__ == "__main__":
    unittest.main()
