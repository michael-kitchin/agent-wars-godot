"""Tests of the platform table and of what an export for each platform must hold."""

from __future__ import annotations

import json
import sys
import tempfile
import unittest
import zipfile
from pathlib import Path
from unittest import mock

from tools import export_client as export
from tools import export_process
from tools.export_platforms import LINUX, MACOS, PLATFORMS, WINDOWS, platform_for

MACOS_DATA = "Agent Wars.app/Contents/Resources/data_AgentWars.Godot_macos_{arch}"


class PlatformTableTests(unittest.TestCase):
    """The table that every export and package tool reads."""

    def test_every_key_resolves_and_an_unknown_key_is_refused(self) -> None:
        """Each platform is found by its key, and a typo names the known keys."""
        for platform in PLATFORMS:
            self.assertIs(platform, platform_for(platform.key))
        with self.assertRaises(ValueError) as refused:
            platform_for("beos")
        self.assertIn("windows, linux, macos", str(refused.exception))

    def test_archive_suffixes_and_presets_are_distinct(self) -> None:
        """Two platforms never write the same download or ask for the same preset."""
        self.assertEqual(len(PLATFORMS), len({platform.archive_suffix for platform in PLATFORMS}))
        self.assertEqual(len(PLATFORMS), len({platform.preset for platform in PLATFORMS}))

    def test_only_macos_is_zipped_and_only_windows_can_run_here(self) -> None:
        """The zip export and the start check follow the platform."""
        self.assertEqual([False, False, True], [platform.zipped_export for platform in PLATFORMS])
        self.assertFalse(LINUX.runs_here)
        self.assertFalse(MACOS.runs_here)
        self.assertEqual(sys.platform == "win32", WINDOWS.runs_here)


class ExportCheckTests(unittest.TestCase):
    """The export check over a fake Linux folder and a fake macOS zip."""

    def make_linux(self, with_program: bool = True, with_assembly: bool = True) -> Path:
        """Makes a Linux export folder with the chosen files."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        folder = Path(holder.name)
        if with_program:
            (folder / LINUX.program).write_bytes(b"x")
        if with_assembly:
            (folder / "data_AgentWars.Godot_linuxbsd_x86_64").mkdir()
            (folder / "data_AgentWars.Godot_linuxbsd_x86_64" / export.ASSEMBLY_NAME).write_bytes(b"x")
        return folder

    def make_macos(self, architectures: tuple[str, ...] = ("arm64", "x86_64"), with_program: bool = True) -> Path:
        """Makes a folder that holds a fake zip of the macOS export."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        folder = Path(holder.name)
        with zipfile.ZipFile(folder / MACOS.export_file, "w") as archive:
            if with_program:
                archive.writestr(MACOS.program, b"x")
            for architecture in architectures:
                archive.writestr(f"{MACOS_DATA.format(arch=architecture)}/{export.ASSEMBLY_NAME}", b"x")
        return folder

    def test_good_exports_have_no_problems(self) -> None:
        """A program and an assembly in every data folder pass."""
        self.assertEqual([], export.find_export_problems("done", 0, self.make_linux(), LINUX))
        self.assertEqual([], export.find_export_problems("done", 0, self.make_macos(), MACOS))

    def test_a_missing_program_or_assembly_is_reported(self) -> None:
        """Each missing file is its own reason."""
        self.assertEqual(
            [f"Missing file: {LINUX.program}"], export.find_export_problems("done", 0, self.make_linux(with_program=False), LINUX)
        )
        problems = export.find_export_problems("done", 0, self.make_linux(with_assembly=False), LINUX)
        self.assertEqual([f"Missing file: {export.ASSEMBLY_NAME} anywhere in the output"], problems)
        self.assertEqual(1, len(export.find_export_problems("done", 0, self.make_macos(with_program=False), MACOS)))

    def test_a_universal_app_with_one_data_folder_is_reported(self) -> None:
        """The platform says how many data folders hold the assembly."""
        problems = export.find_export_problems("done", 0, self.make_macos(("arm64",)), MACOS)
        self.assertEqual(["The export holds 1 copies of AgentWars.Godot.dll, not 2."], problems)

    def test_a_missing_or_damaged_zip_leaves_the_program_missing(self) -> None:
        """No zip means no program and no assembly."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        folder = Path(holder.name)
        self.assertEqual(2, len(export.find_export_problems("done", 0, folder, MACOS)))
        (folder / MACOS.export_file).write_bytes(b"not a zip")
        self.assertEqual(2, len(export.find_export_problems("done", 0, folder, MACOS)))

    def test_an_unlisted_warning_fails_and_a_listed_one_passes(self) -> None:
        """A WARNING line is harmless only when the platform lists its exact text."""
        folder = self.make_linux()
        text = "\x1b[91mWARNING: something odd\x1b[0m\ndone"
        problems = export.find_export_problems(text, 0, folder, LINUX)
        self.assertEqual(1, len(problems))
        self.assertIn("WARNING: something odd", problems[0])
        listed = LINUX.__class__(**{**LINUX.__dict__, "allowed_warnings": ("WARNING: something odd",)})
        self.assertEqual([], export.find_export_problems(text, 0, folder, listed))


class MacosNoticeTests(unittest.TestCase):
    """The runtime notice check reads the configurations inside Godot's zip."""

    def make_case(self, versions: dict[str, str]) -> tuple[Path, Path]:
        """Makes an export folder with a zip whose data folders hold the given versions, and a root with licenses."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        base = Path(holder.name)
        output, root = base / "out", base / "root"
        output.mkdir()
        with zipfile.ZipFile(output / MACOS.export_file, "w") as archive:
            for architecture, version in versions.items():
                config = {"runtimeOptions": {"includedFrameworks": [{"name": "Microsoft.NETCore.App", "version": version}]}}
                archive.writestr(
                    f"{MACOS_DATA.format(arch=architecture)}/{export.CLIENT_RUNTIME_CONFIG_NAME}", json.dumps(config)
                )
        (root / "licenses" / "dotnet-runtime-10.0.2").mkdir(parents=True)
        return output, root

    def test_two_configurations_that_agree_pass(self) -> None:
        """Both architectures name the version that licenses/ holds."""
        output, root = self.make_case({"arm64": "10.0.2", "x86_64": "10.0.2"})
        self.assertEqual([], export.find_notice_problems(output, root, MACOS))

    def test_two_configurations_that_disagree_are_reported(self) -> None:
        """One runtime for each architecture would need two notice folders."""
        output, root = self.make_case({"arm64": "10.0.2", "x86_64": "10.0.3"})
        problems = export.find_notice_problems(output, root, MACOS)
        self.assertEqual(1, len(problems))
        self.assertIn("10.0.2, 10.0.3", problems[0])

    def test_a_missing_configuration_is_reported(self) -> None:
        """One data folder where two are expected."""
        output, root = self.make_case({"arm64": "10.0.2"})
        self.assertEqual(["The export holds 1 copies of AgentWars.Godot.runtimeconfig.json, not 2."], export.find_notice_problems(output, root, MACOS))

    def test_a_damaged_zip_is_reported(self) -> None:
        """An unreadable zip is one sentence."""
        output, root = self.make_case({"arm64": "10.0.2", "x86_64": "10.0.2"})
        (output / MACOS.export_file).write_bytes(b"not a zip")
        self.assertEqual(1, len(export.find_notice_problems(output, root, MACOS)))


class RunExportTests(unittest.TestCase):
    """The export command stops a Godot that stays idle after it has finished, and only then."""

    def make_folder(self) -> Path:
        """A new empty folder that is removed after the test."""
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        return Path(folder.name)

    def test_an_idle_program_after_the_finished_line_is_stopped_as_a_success(self) -> None:
        """The platform's finished line starts a grace period, and the end of it stops the program."""
        script = "import time; print('\\x1b[92m[ DONE ] export', flush=True); time.sleep(600)"
        with mock.patch.object(export_process, "EXPORT_EXIT_GRACE_SECONDS", 1):
            text, code = export_process.run_export(sys.executable, ["-c", script], MACOS, 300, self.make_folder())
        self.assertEqual(0, code)
        self.assertIn("[ DONE ] export", text)
        self.assertIn("stayed idle", text)

    def test_a_program_that_exits_keeps_its_own_code(self) -> None:
        """A normal exit is returned as it is."""
        script = "print('hello'); raise SystemExit(3)"
        text, code = export_process.run_export(sys.executable, ["-c", script], LINUX, 300, self.make_folder())
        self.assertEqual(3, code)
        self.assertIn("hello", text)

    def test_a_program_that_cannot_start_is_a_failure(self) -> None:
        """A missing program is one sentence and code -1."""
        text, code = export_process.run_export("aw-no-such-program-" + "x" * 8, [], LINUX, 300, self.make_folder())
        self.assertEqual(-1, code)
        self.assertIn("Could not start", text)

    def test_idle_counts_from_the_later_of_the_finished_line_and_the_last_change(self) -> None:
        """A copy that goes on after the finished line holds the stop off, and nothing stops before that line."""
        grace = export_process.EXPORT_EXIT_GRACE_SECONDS
        self.assertFalse(export_process.is_idle(None, 0.0, 10.0 * grace))
        self.assertTrue(export_process.is_idle(100.0, 0.0, 100.0 + grace + 1))
        self.assertFalse(export_process.is_idle(100.0, 150.0, 100.0 + grace + 1))
        self.assertTrue(export_process.is_idle(100.0, 150.0, 150.0 + grace + 1))

    def test_the_folder_signature_changes_with_a_new_or_a_grown_file(self) -> None:
        """A new file and a longer file each change it, and a missing folder is all zeros."""
        folder = self.make_folder()
        self.assertEqual((0, 0, 0), export_process.folder_signature(folder / "missing"))
        empty = export_process.folder_signature(folder)
        (folder / "data").mkdir()
        (folder / "data" / "a.dll").write_bytes(b"x")
        one = export_process.folder_signature(folder)
        self.assertNotEqual(empty, one)
        self.assertEqual((1, 1), one[:2])
        with (folder / "data" / "a.dll").open("ab") as stream:
            stream.write(b"yz")
        self.assertEqual((1, 3), export_process.folder_signature(folder)[:2])


if __name__ == "__main__":
    unittest.main()
