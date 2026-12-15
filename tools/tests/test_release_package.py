"""Tests for tools.release_package that never start Godot or export."""

from __future__ import annotations

import hashlib
import tempfile
import unittest
import zipfile
from pathlib import Path

from tools import release_package as package


def sha256(data: bytes) -> str:
    """The hex SHA-256 of some bytes."""
    return hashlib.sha256(data).hexdigest()


class VersionAndNameTests(unittest.TestCase):
    """The version, the tag and the names."""

    def write_project(self, text: str) -> Path:
        """Writes a project file with the text and returns it."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        path = Path(holder.name) / "project.godot"
        path.write_text(text, encoding="utf-8")
        return path

    def test_version_is_read(self) -> None:
        """The value of config/version is returned."""
        project = self.write_project('[application]\nconfig/name="X"\nconfig/version="0.1.0-preview.1"\n')
        self.assertEqual("0.1.0-preview.1", package.read_project_version(project))

    def test_missing_and_empty_versions_are_refused(self) -> None:
        """No version, or an empty one, is an error."""
        for text in ('[application]\nconfig/name="X"\n', '[application]\nconfig/version=""\n'):
            with self.assertRaises(ValueError):
                package.read_project_version(self.write_project(text))

    def test_the_real_project_has_a_version(self) -> None:
        """The repository's own project names the preview."""
        self.assertEqual("0.1.0-preview.1", package.read_project_version(package.PROJECT_FILE))

    def test_tag_must_be_v_and_the_version(self) -> None:
        """A match passes, a mismatch and a missing v are refused."""
        self.assertIsNone(package.check_tag("v0.1.0", "0.1.0"))
        self.assertIsNotNone(package.check_tag("v0.1.1", "0.1.0"))
        self.assertIsNotNone(package.check_tag("0.1.0", "0.1.0"))

    def test_untagged_needs_a_hex_sha_of_seven_or_more(self) -> None:
        """Short and non-hex values are refused."""
        self.assertIsNone(package.check_untagged("abcdef0"))
        self.assertIsNotNone(package.check_untagged("abcdef"))
        self.assertIsNotNone(package.check_untagged("ghijklmn"))

    def test_package_names(self) -> None:
        """A tagged and an untagged name."""
        self.assertEqual("AgentWars-0.1.0-windows-x86_64", package.package_name("0.1.0", None))
        self.assertEqual(
            "AgentWars-0.1.0-untagged-abcdef0-windows-x86_64", package.package_name("0.1.0", "ABCDEF0123456")
        )


class PackageProblemTests(unittest.TestCase):
    """What makes a folder a release."""

    MAPS = ["global", "alaska"]

    def make_package(self) -> Path:
        """Makes a complete package folder in a temporary directory."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        folder = Path(holder.name) / "package"
        for relative in (
            "AgentWars.exe",
            "AgentWars.pck",
            "data_AgentWars.Godot_windows_x86_64/AgentWars.Godot.dll",
            "data_AgentWars.Godot_windows_x86_64/AgentWars.Host.exe",
            "LICENSE",
            "THIRD-PARTY-NOTICES.md",
            "OFL.txt",
            "README.md",
            "licenses/godot-4.7.2/COPYRIGHT.txt",
            "licenses/dotnet-runtime-10.0.2/THIRD-PARTY-NOTICES.TXT",
        ):
            self.write(folder, relative, b"x")
        generated = folder / "data" / "generated"
        lines = []
        for map_id in self.MAPS:
            relative = f"elevation/{map_id}/elevation_pack.json.zip"
            self.write(generated, relative, map_id.encode())
            lines.append(f"{sha256(map_id.encode())}  {relative}\n")
        lines.append(f"{sha256(b'unused')}  elevation/other/elevation_pack.json.zip\n")
        (generated / "SHA256SUMS").write_text("".join(lines), encoding="utf-8", newline="\n")
        return folder

    @staticmethod
    def write(folder: Path, relative: str, data: bytes) -> None:
        """Writes a file below the folder."""
        path = folder / relative
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(data)

    def test_complete_package_has_no_problems(self) -> None:
        """A pack that was not copied is fine."""
        self.assertEqual([], package.find_package_problems(self.make_package(), self.MAPS))

    def test_each_required_file_is_reported_when_missing(self) -> None:
        """Removing any one required file gives one problem naming it."""
        for pattern in package.REQUIRED_PATTERNS:
            folder = self.make_package()
            for path in list(folder.rglob("*")):
                relative = path.relative_to(folder).as_posix()
                if path.is_file() and relative != "data/generated/SHA256SUMS" or pattern == "data/generated/SHA256SUMS":
                    from fnmatch import fnmatchcase

                    if path.is_file() and fnmatchcase(relative, pattern):
                        path.unlink()
            problems = package.find_package_problems(folder, self.MAPS)
            self.assertIn(f"Missing file: {pattern}", problems)

    def test_two_matches_of_a_wildcard_pattern_are_reported(self) -> None:
        """A second runtime notices folder, or a second data folder, is not a clean release."""
        folder = self.make_package()
        extra = folder / "licenses" / "dotnet-runtime-0.0.1" / "THIRD-PARTY-NOTICES.TXT"
        extra.parent.mkdir(parents=True)
        extra.write_text("x", encoding="utf-8")
        self.assertEqual(
            ["More than one file matches: licenses/dotnet-runtime-*/THIRD-PARTY-NOTICES.TXT"],
            package.find_package_problems(folder, self.MAPS),
        )

    def test_missing_map_pack_is_reported(self) -> None:
        """A map without its elevation pack fails."""
        folder = self.make_package()
        (folder / "data/generated/elevation/alaska/elevation_pack.json.zip").unlink()
        problems = package.find_package_problems(folder, self.MAPS)
        self.assertIn("Missing file: data/generated/elevation/alaska/elevation_pack.json.zip", problems)

    def test_each_forbidden_pattern_is_reported_in_any_case(self) -> None:
        """Every forbidden name is found, whatever its case."""
        samples = {
            "*.pdb": "A.PDB",
            "*.agentwars": "m.agentwars",
            "*.sqlite": "m.sqlite",
            "*.sqlite3": "m.sqlite3",
            "*.db": "m.db",
            "commander-key.bin": "sub/Commander-Key.bin",
            "settings.cfg": "settings.cfg",
            "*.log": "godot.log",
            ".env*": ".env.local",
            "*.pfx": "c.pfx",
            "*.p12": "c.p12",
            "*.pem": "c.pem",
            "*.key": "c.KEY",
        }
        self.assertEqual(set(samples), set(package.FORBIDDEN_PATTERNS))
        for pattern, name in samples.items():
            folder = self.make_package()
            self.write(folder, name, b"x")
            problems = package.find_package_problems(folder, self.MAPS)
            self.assertEqual([f"Forbidden file: {name} (matches {pattern})"], problems)

    def test_damaged_pack_is_reported(self) -> None:
        """A copied pack whose sum differs from SHA256SUMS fails."""
        folder = self.make_package()
        self.write(folder, "data/generated/elevation/global/elevation_pack.json.zip", b"changed")
        self.assertEqual(
            ["Damaged pack: data/generated/elevation/global/elevation_pack.json.zip"],
            package.find_package_problems(folder, self.MAPS),
        )


class ZipAndSumsTests(unittest.TestCase):
    """The zip and the sums file."""

    def make_zip(self) -> tuple[Path, Path]:
        """Zips a small folder and returns the folder and the zip."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        base = Path(holder.name)
        folder = base / "content"
        (folder / "b").mkdir(parents=True)
        (folder / "b" / "z.txt").write_text("z", encoding="utf-8")
        (folder / "a.txt").write_text("a", encoding="utf-8")
        (folder / "B.txt").write_text("B", encoding="utf-8")
        zip_path = base / "AgentWars-1-windows-x86_64.zip"
        package.write_zip(folder, zip_path)
        return folder, zip_path

    def test_top_folder_order_and_slashes(self) -> None:
        """Names sit under a top folder named like the zip, in ordinal order, with forward slashes."""
        _, zip_path = self.make_zip()
        with zipfile.ZipFile(zip_path) as archive:
            names = archive.namelist()
        top = "AgentWars-1-windows-x86_64"
        self.assertEqual([f"{top}/B.txt", f"{top}/a.txt", f"{top}/b/z.txt"], names)

    def test_sums_file_format(self) -> None:
        """One line, the hex sum, two spaces, the zip's name and a line feed."""
        _, zip_path = self.make_zip()
        sums = zip_path.parent / "SHA256SUMS.txt"
        digest = package.write_sums(zip_path, sums)
        self.assertEqual(f"{sha256(zip_path.read_bytes())}  {zip_path.name}\n", sums.read_bytes().decode("utf-8"))
        self.assertEqual(digest, sha256(zip_path.read_bytes()))


class CommandLineTests(unittest.TestCase):
    """The refusals that need no Godot."""

    def test_neither_tag_nor_untagged_is_bad_usage(self) -> None:
        """A run with no name exits with 2."""
        self.assertEqual(2, package.main(["--output", tempfile.gettempdir()]))

    def test_mismatched_tag_exits_with_1(self) -> None:
        """A tag for another version is refused before anything is exported."""
        self.assertEqual(1, package.main(["--tag", "v9.9.9", "--output", tempfile.gettempdir()]))

    def test_tag_and_untagged_together_are_refused(self) -> None:
        """The two options exclude each other."""
        with self.assertRaises(SystemExit):
            package.main(["--tag", "v1", "--untagged", "abcdef0"])


if __name__ == "__main__":
    unittest.main()
