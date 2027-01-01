"""Tests of the clean-machine tool's pieces, with no Docker, no process and no download."""

from __future__ import annotations

import json
import os
import re
import tempfile
import unittest
from pathlib import Path
from unittest import mock

from tools.clean_machine import common, linux, windows


class SettingsAndParsingTests(unittest.TestCase):
    """The settings text and the lines that the checks read."""

    def test_the_settings_parse_with_one_human_seat_and_a_free_port(self) -> None:
        """One human, one AI, a short match, a free port and no secret."""
        settings = json.loads(common.settings_text())
        self.assertEqual(0, settings["port"])
        self.assertEqual(["human", "ai"], [seat["kind"] for seat in settings["seats"]])
        self.assertEqual(common.MATCH_TURNS, settings["turns"])
        self.assertNotIn("key", common.settings_text().lower())

    def test_the_listening_line_is_parsed(self) -> None:
        """The port comes from the first matching line, and none yet gives None."""
        self.assertEqual(51234, common.parse_listening_port("log\nListening on port 51234\n"))
        self.assertIsNone(common.parse_listening_port("Starting"))


class EnvironmentTests(unittest.TestCase):
    """The environment of every process that a check starts."""

    def make_path(self) -> tuple[str, Path, Path, Path]:
        """Makes three fake folders: one with ``dotnet``, one with ``dotnet.exe`` and one with neither."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        base = Path(holder.name)
        plain, unix, windows_style = base / "plain", base / "unix", base / "win"
        for folder in (plain, unix, windows_style):
            folder.mkdir()
        (unix / "dotnet").write_bytes(b"x")
        (windows_style / "dotnet.exe").write_bytes(b"x")
        return os.pathsep.join([str(unix), str(plain), str(windows_style)]), plain, unix, windows_style

    def test_folders_with_a_dotnet_program_leave_the_path(self) -> None:
        """Both names are recognised, so the test passes on Windows and Linux."""
        path, plain, _, _ = self.make_path()
        self.assertEqual(str(plain), common.without_dotnet(path))

    def test_the_scrubbed_environment_has_no_secret_no_dotnet_and_scratch_profiles(self) -> None:
        """Secrets and DOTNET_ROOT variables are gone and the user folders are under the scratch root."""
        path, plain, _, _ = self.make_path()
        scratch = tempfile.TemporaryDirectory()
        self.addCleanup(scratch.cleanup)
        fake = {name: "secret" for name in common.SECRET_VARIABLES} | {
            "DOTNET_ROOT": "x",
            "DOTNET_ROOT_X64": "x",
            "PATH": path,
            "APPDATA": "real",
            "LOCALAPPDATA": "real",
            "HOME": "real",
        }
        with mock.patch.dict(os.environ, fake, clear=True):
            environment = common.scrubbed_environment(Path(scratch.name))
        for name in (*common.SECRET_VARIABLES, "DOTNET_ROOT", "DOTNET_ROOT_X64"):
            self.assertNotIn(name, environment)
        self.assertEqual(str(plain), environment["PATH"])
        for name in ("HOME", "APPDATA", "LOCALAPPDATA"):
            self.assertTrue(environment[name].startswith(scratch.name), name)


class DockerCommandTests(unittest.TestCase):
    """The command that starts the container."""

    def test_the_command_is_read_only_named_removed_and_free_of_secrets(self) -> None:
        """``--rm``, the prefix, bind mounts with ``readonly`` and no ``-v`` or ``-e``."""
        name = linux.container_name("aw-test-")
        command = linux.docker_run_command(name, Path("AgentWars-1-linux-x86_64.tar.gz").resolve(), picture=False)
        self.assertIn("--rm", command)
        self.assertTrue(name.startswith("aw-test-") and len(name) == len("aw-test-") + 8)
        self.assertEqual(name, command[command.index("--name") + 1])
        mounts = [part for part in command if part.startswith("type=bind")]
        self.assertEqual(2, len(mounts))
        self.assertTrue(all(mount.endswith(",readonly") for mount in mounts))
        self.assertNotIn("-v", command)
        self.assertNotIn("-e", command)
        self.assertNotIn("--env", command)
        for secret in common.SECRET_VARIABLES:
            self.assertFalse(any(secret in part for part in command), secret)
        self.assertEqual("no-picture", linux.script_arguments("/download/x", picture=False)[6])
        self.assertEqual("picture", linux.script_arguments("/download/x", picture=True)[6])

    def test_the_image_is_ubuntu_and_the_script_is_in_the_repository(self) -> None:
        """The check starts from a plain image, and the script it mounts exists."""
        self.assertEqual("ubuntu:24.04", linux.IMAGE)
        self.assertTrue(linux.SCRIPT_PATH.is_file())
        self.assertNotIn(b"\r", linux.SCRIPT_PATH.read_bytes())

    def test_a_folder_download_is_written_to_a_tar_and_a_plain_file_is_refused(self) -> None:
        """A folder becomes a scratch tar.gz, and a zip is not a Linux download."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        base = Path(holder.name)
        folder = base / "export"
        folder.mkdir()
        (folder / "AgentWars.x86_64").write_bytes(b"x")
        archive = linux.prepare_archive(folder, base)
        self.assertTrue(archive.name.endswith(".tar.gz") and archive.is_file())
        with self.assertRaises(ValueError):
            linux.prepare_archive(base / "AgentWars.zip", base)

    def test_docker_stays_on_the_path_when_its_folder_also_holds_dotnet(self) -> None:
        """GitHub's Ubuntu machines keep both programs in ``/usr/bin``, and the secrets still go."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        shared = Path(holder.name) / "bin"
        shared.mkdir()
        for name in ("docker", "dotnet"):
            (shared / name).write_bytes(b"x")
        fake = {name: "secret" for name in common.SECRET_VARIABLES} | {"PATH": str(shared)}
        seen: list[dict[str, str]] = []

        def answers(environment: dict[str, str]) -> bool:
            seen.append(environment)
            return False

        with (
            mock.patch.dict(os.environ, fake, clear=True),
            mock.patch.object(linux, "new_scratch_folder", return_value=Path(holder.name) / "scratch"),
            mock.patch.object(linux, "docker_answers", side_effect=answers),
            mock.patch.object(linux.subprocess, "run"),
        ):
            linux.run_linux_check(Path(holder.name))
        self.assertEqual(str(shared), seen[0]["PATH"])
        for name in common.SECRET_VARIABLES:
            self.assertNotIn(name, seen[0])

    def test_docker_that_does_not_answer_means_the_check_did_not_run(self) -> None:
        """One sentence, exit code 1, and nothing started."""
        with mock.patch.object(linux, "docker_answers", return_value=False), mock.patch.object(
            linux.subprocess, "run"
        ) as run:
            self.assertEqual(1, linux.run_linux_check(Path(tempfile.gettempdir())))
        # Only the cleanup of a container that never existed may run.
        self.assertTrue(all(call.args[0][:2] == ["docker", "rm"] for call in run.call_args_list))


class WindowsProgramTests(unittest.TestCase):
    """Which client program the Windows check starts."""

    def test_the_window_program_is_used_when_there_is_no_console_program(self) -> None:
        """A release export has no console program, and a debug export has one."""
        from tools import export_client

        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        folder = Path(holder.name)
        self.assertEqual(folder / "AgentWars.exe", export_client.exported_program(folder))
        (folder / "AgentWars.console.exe").write_bytes(b"x")
        self.assertEqual(folder / "AgentWars.console.exe", export_client.exported_program(folder))

    def test_the_host_program_is_found_in_the_data_folder(self) -> None:
        """The host sits in the platform's data folder."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        folder = Path(holder.name)
        self.assertIsNone(windows.find_host_program(folder))
        (folder / "data_AgentWars.Godot_windows_x86_64").mkdir()
        (folder / "data_AgentWars.Godot_windows_x86_64" / "AgentWars.Host.exe").write_bytes(b"x")
        self.assertIsNotNone(windows.find_host_program(folder))


class ReadmeTests(unittest.TestCase):
    """The README tells a Linux player to install exactly what the clean check installs."""

    def test_the_readme_installs_every_package_the_clean_check_does(self) -> None:
        """Every package of ``LINUX_PACKAGES`` is on the README's ``apt install`` line."""
        readme = (Path(__file__).resolve().parents[2] / "README.md").read_text(encoding="utf-8")
        lines = [line for line in readme.splitlines() if "apt install" in line]
        self.assertEqual(1, len(lines), "The README should have one apt install line.")
        words = lines[0].split()
        for package in common.LINUX_PACKAGES:
            self.assertIn(package, words)

    def test_the_readme_links_its_two_shipped_files_relatively_and_the_rest_absolutely(self) -> None:
        """Only ``LICENSE`` and ``THIRD-PARTY-NOTICES.md`` sit beside the README in a download."""
        readme = (Path(__file__).resolve().parents[2] / "README.md").read_text(encoding="utf-8")
        relative = {
            target
            for target in re.findall(r"\]\(([^)\s]+)\)", readme)
            if not target.startswith(("http://", "https://", "#"))
        }
        self.assertEqual({"LICENSE", "THIRD-PARTY-NOTICES.md"}, relative)


if __name__ == "__main__":
    unittest.main()
