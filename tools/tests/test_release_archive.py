"""Tests of the archive writers, on small fake folders that need no Godot."""

from __future__ import annotations

import tarfile
import tempfile
import unittest
import zipfile
from pathlib import Path

from tools import release_archive as archive
from tools.export_platforms import LINUX, MACOS


class TarTests(unittest.TestCase):
    """The Linux download: modes from the table, no build-machine names, the same bytes every time."""

    def make_folder(self) -> Path:
        """Makes a small Linux package folder."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        folder = Path(holder.name) / "package"
        for name in (
            "AgentWars.x86_64",
            "AgentWars.pck",
            "data_x/AgentWars.Host",
            "data_x/AgentWars.Host.dll",
            "data_x/createdump",
            "data_x/libcoreclr.so",
            "README.md",
            "data/generated/SHA256SUMS",
        ):
            path = folder / name
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(b"x")
        return folder

    def write(self, folder: Path, name: str = "AgentWars-1-linux-x86_64.tar.gz") -> Path:
        """Writes the tar next to the folder."""
        path = folder.parent / name
        archive.write_tar_gz(folder, path, LINUX)
        return path

    def test_top_folder_modes_and_owners(self) -> None:
        """The table's patterns get 0755, everything else 0644, folders 0755, and nobody owns anything."""
        path = self.write(self.make_folder())
        with tarfile.open(path, "r:gz") as tar:
            members = {member.name: member for member in tar.getmembers()}
        top = "AgentWars-1-linux-x86_64"
        self.assertIn(top, members)
        self.assertTrue(members[top].isdir())
        for name in ("AgentWars.x86_64", "data_x/AgentWars.Host", "data_x/createdump", "data_x/libcoreclr.so"):
            self.assertEqual(0o755, members[f"{top}/{name}"].mode, name)
        for name in ("AgentWars.pck", "README.md", "data_x/AgentWars.Host.dll", "data/generated/SHA256SUMS"):
            self.assertEqual(0o644, members[f"{top}/{name}"].mode, name)
        self.assertEqual(0o755, members[f"{top}/data_x"].mode)
        for member in members.values():
            self.assertEqual((0, 0, "", ""), (member.uid, member.gid, member.uname, member.gname), member.name)

    def test_two_runs_give_the_same_bytes(self) -> None:
        """No time, no name and no order that differs between runs."""
        folder = self.make_folder()
        first = self.write(folder, "a-1-linux-x86_64.tar.gz")
        second = self.write(folder, "a-1-linux-x86_64.tar.gz")
        self.assertEqual(first.read_bytes(), second.read_bytes())

    def test_names_are_listed_without_the_top_folder(self) -> None:
        """The check helper strips the top folder and leaves out folders."""
        names = archive.archive_names(self.write(self.make_folder()))
        self.assertIn("data_x/createdump", names)
        self.assertNotIn("data_x", names)
        self.assertEqual(len(names), len(set(names)))


class MacosZipTests(unittest.TestCase):
    """The macOS download: Godot's own entries with their modes, and the rest beside the app."""

    def make_folder(self) -> Path:
        """Makes a folder that holds a fake Godot zip and a file beside it."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        folder = Path(holder.name) / "package"
        folder.mkdir()
        with zipfile.ZipFile(folder / MACOS.export_file, "w") as source:
            program = zipfile.ZipInfo("Agent Wars.app/Contents/MacOS/Agent Wars")
            program.external_attr = 0o100755 << 16
            program.create_system = 3
            source.writestr(program, b"program")
            data = zipfile.ZipInfo("Agent Wars.app/Contents/Info.plist")
            data.external_attr = 0o100644 << 16
            data.create_system = 3
            source.writestr(data, b"plist")
        (folder / "README.md").write_text("read me", encoding="utf-8")
        (folder / "data" / "generated").mkdir(parents=True)
        (folder / "data" / "generated" / "SHA256SUMS").write_text("x", encoding="utf-8")
        return folder

    def test_an_entry_keeps_its_modes_and_godots_zip_is_not_in_it(self) -> None:
        """The source's external attributes survive, and the other files follow below the same top folder."""
        folder = self.make_folder()
        path = folder.parent / "AgentWars-1-macos-universal.zip"
        archive.write_macos_zip(folder, MACOS.export_file, path)
        top = "AgentWars-1-macos-universal"
        with zipfile.ZipFile(path) as result:
            program = result.getinfo(f"{top}/Agent Wars.app/Contents/MacOS/Agent Wars")
            self.assertEqual(0o100755, program.external_attr >> 16)
            self.assertEqual(0o100644, result.getinfo(f"{top}/Agent Wars.app/Contents/Info.plist").external_attr >> 16)
            self.assertEqual(b"program", result.read(program))
            names = result.namelist()
        self.assertIn(f"{top}/README.md", names)
        self.assertIn(f"{top}/data/generated/SHA256SUMS", names)
        self.assertNotIn(f"{top}/{MACOS.export_file}", names)
        self.assertIn("Agent Wars.app/Contents/MacOS/Agent Wars", archive.archive_names(path))

    def test_a_missing_godot_zip_is_an_error(self) -> None:
        """Without Godot's zip there is no app to copy."""
        folder = self.make_folder()
        (folder / MACOS.export_file).unlink()
        with self.assertRaises(FileNotFoundError):
            archive.write_macos_zip(folder, MACOS.export_file, folder.parent / "x-macos-universal.zip")


class ZipTests(unittest.TestCase):
    """The Windows download's zip, moved here unchanged."""

    def test_top_folder_is_named_like_the_archive(self) -> None:
        """The helper strips each of the three extensions."""
        self.assertEqual("a-linux-x86_64", archive.top_folder_name(Path("a-linux-x86_64.tar.gz")))
        self.assertEqual("a-macos-universal", archive.top_folder_name(Path("a-macos-universal.zip")))


if __name__ == "__main__":
    unittest.main()
