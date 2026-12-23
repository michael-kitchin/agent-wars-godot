"""The Windows check: a download on this machine with a scratch profile and no installed .NET on the path.

It is not a clean machine, so the release checklist keeps the owner's test on one.
"""

from __future__ import annotations

import shutil
import subprocess
import threading
import time
import zipfile
from pathlib import Path
from typing import Final

from tools.check_scene import QUIT_AFTER_FRAMES, find_problems
from tools.clean_machine.common import (
    ALLOWED_CLIENT_LINES,
    CLIENT_TIME_LIMIT_SECONDS,
    FAILED_PREFIX,
    LISTEN_TIME_LIMIT_SECONDS,
    MATCH_ENDED_LINE,
    MATCH_TIME_LIMIT_SECONDS,
    PASSED_LINE,
    new_scratch_folder,
    parse_listening_port,
    scrubbed_environment,
    settings_text,
)
from tools.export_client import exported_program
from tools.export_platforms import WINDOWS

POLL_SECONDS: Final[float] = 0.5


def find_host_program(folder: Path) -> Path | None:
    """The host program in the download's data folder, or None when the download holds none."""
    found = sorted(folder.glob(f"{WINDOWS.data_folder_glob}/{WINDOWS.host_program}"))
    return found[0] if found else None


def unpack(download: Path, scratch: Path) -> Path:
    """
    Why this exists:
        The check starts the program from a folder it can write to nothing in, so a zip is unpacked into the scratch folder.
    When to use:
        Before the check starts.
    What to expect:
        The folder that holds the program: the download itself when it is a folder, or the zip's single top folder.
    """
    if download.is_dir():
        return download
    target = scratch / "unpacked"
    with zipfile.ZipFile(download) as archive:
        archive.extractall(target)
    tops = [path for path in target.iterdir() if path.is_dir()]
    return tops[0] if len(tops) == 1 else target


def client_problems(folder: Path, environment: dict[str, str], scratch: Path) -> list[str]:
    """
    Why this exists:
        Start the client headless as a player's machine would and read what it printed.
    When to use:
        First, before the host.
    What to expect:
        The reasons it failed, empty when it printed its ready line and no error line.
    """
    try:
        result = subprocess.run(
            [str(exported_program(folder)), "--headless", "--quit-after", str(QUIT_AFTER_FRAMES)],
            capture_output=True,
            text=True,
            encoding="utf-8",
            errors="replace",
            timeout=CLIENT_TIME_LIMIT_SECONDS,
            check=False,
            env=environment,
            cwd=scratch,
        )
    except (OSError, subprocess.TimeoutExpired) as error:
        return [f"The client did not run: {type(error).__name__}."]
    text = result.stdout + "\n" + result.stderr
    print(text)
    problems = [problem for problem in find_problems(text) if problem.removeprefix("Error line: ") not in ALLOWED_CLIENT_LINES]
    if result.returncode != 0:
        problems.append(f"The client exited with code {result.returncode}")
    return problems


def match_problems(host: Path, environment: dict[str, str], scratch: Path) -> list[str]:
    """
    Why this exists:
        Prove that the dedicated host finds the download's packs by itself and plays a short match with a joiner.
    When to use:
        After the client check.
    What to expect:
        The reasons it failed, empty when both programs exited with 0 and the host said that the match ended.
    """
    settings = scratch / "settings.json"
    settings.write_text(settings_text(), encoding="utf-8", newline="\n")
    command = [str(host), "dedicated", "--settings", str(settings), "--matches", str(scratch / "matches"), "--logs", str(scratch / "logs")]
    process = subprocess.Popen(
        command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8", errors="replace", env=environment, cwd=scratch
    )
    lines: list[str] = []

    def read() -> None:
        assert process.stdout is not None
        for line in process.stdout:
            lines.append(line)

    reader = threading.Thread(target=read, daemon=True)
    reader.start()
    try:
        port = _wait_for_port(process, lines)
        if port is None:
            return ["The host never said that it was listening."]
        try:
            joined = subprocess.run(
                [str(host), "join", "--seat", "1", "--port", str(port)],
                capture_output=True,
                text=True,
                encoding="utf-8",
                errors="replace",
                timeout=MATCH_TIME_LIMIT_SECONDS,
                check=False,
                env=environment,
                cwd=scratch,
            )
        except (OSError, subprocess.TimeoutExpired) as error:
            return [f"The joiner did not finish: {type(error).__name__}."]
        print(joined.stdout + joined.stderr)
        problems = [f"The joiner exited with code {joined.returncode}"] if joined.returncode != 0 else []
        if problems and process.poll() is None:
            # A host whose only player failed waits in its lobby for good, so it is stopped at once, as the Linux check does.
            process.kill()
        try:
            host_code = process.wait(timeout=MATCH_TIME_LIMIT_SECONDS)
        except subprocess.TimeoutExpired:
            return [*problems, "The host did not exit after the match."]
        reader.join(timeout=30)
        print("".join(lines))
        if host_code != 0:
            problems.append(f"The host exited with code {host_code}")
        if MATCH_ENDED_LINE not in "".join(lines):
            problems.append("The host never said that the match ended.")
        return problems
    finally:
        if process.poll() is None:
            process.kill()
            process.wait()


def _wait_for_port(process: subprocess.Popen[str], lines: list[str]) -> int | None:
    """Wait for the host's ``Listening on port`` line, or for the host to exit, whichever comes first."""
    started = time.monotonic()
    while time.monotonic() - started < LISTEN_TIME_LIMIT_SECONDS:
        port = parse_listening_port("".join(lines))
        if port is not None:
            return port
        if process.poll() is not None:
            return parse_listening_port("".join(lines))
        time.sleep(POLL_SECONDS)
    return None


def run_windows_check(download: Path) -> int:
    """
    Why this exists:
        Prove that a Windows download starts and plays a short match with a scratch profile and no installed .NET on the path.
    When to use:
        By the command line, after a package or an export.
    What to expect:
        0 when every step passed and ``CLEAN CHECK PASSED`` is printed, otherwise 1 with the reasons.
    """
    scratch = new_scratch_folder()
    try:
        environment = scrubbed_environment(scratch)
        folder = unpack(download.resolve(), scratch)
        host = find_host_program(folder)
        if host is None:
            problems = ["The download holds no host program."]
        else:
            problems = client_problems(folder, environment, scratch) or match_problems(host, environment, scratch)
        if problems:
            print(f"{FAILED_PREFIX}: {'; '.join(problems)}")
            return 1
        print(PASSED_LINE)
        return 0
    finally:
        shutil.rmtree(scratch, ignore_errors=True)
