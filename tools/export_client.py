"""Export the Godot client for Windows and prove that the exported program starts.

Run it as ``python -m tools.export_client``. It needs ``GODOT_PATH`` and the
4.7.2 mono export templates (see AGENTS.md, Godot Setup).
"""

from __future__ import annotations

import argparse
import os
import shutil
import subprocess
import sys
from pathlib import Path
from typing import Final

from tools.check_scene import QUIT_AFTER_FRAMES, find_problems

REPO_ROOT: Final[Path] = Path(__file__).resolve().parent.parent
CLIENT_DIR: Final[Path] = REPO_ROOT / "AgentWars.Godot"
DIST_DIR: Final[Path] = REPO_ROOT / "dist"
DEFAULT_OUTPUT: Final[Path] = DIST_DIR / "windows"
PROGRAM_NAME: Final[str] = "AgentWars.exe"
CONSOLE_PROGRAM_NAME: Final[str] = "AgentWars.console.exe"
ASSEMBLY_NAME: Final[str] = "AgentWars.Godot.dll"
EXPORT_TIME_LIMIT_SECONDS: Final[int] = 600
START_TIME_LIMIT_SECONDS: Final[int] = 60


def is_cleanable(folder: Path, dist_dir: Path = DIST_DIR) -> bool:
    """
    Why this exists:
        Keep ``--clean`` from deleting anything but a folder of build output.
    When to use:
        Before removing an output folder.
    What to expect:
        True only for a folder strictly below ``dist_dir``.
    """
    resolved = folder.resolve()
    root = dist_dir.resolve()
    return resolved != root and root in resolved.parents


def find_export_problems(output: str, exit_code: int, folder: Path) -> list[str]:
    """
    Why this exists:
        Decide from the export's text, exit code and files whether it worked, because Godot exits with 0 after errors.
    When to use:
        After the export command finishes.
    What to expect:
        A list of reasons, empty when the export is good.
    """
    problems = [
        f"Error line: {line.strip()}"
        for line in find_problems(output)
        if not line.startswith("Missing line:")
    ]
    if exit_code != 0:
        problems.append(f"Godot exited with code {exit_code}")
    if not (folder / PROGRAM_NAME).is_file():
        problems.append(f"Missing file: {PROGRAM_NAME}")
    if not any(folder.rglob(ASSEMBLY_NAME)):
        problems.append(f"Missing file: {ASSEMBLY_NAME} anywhere in the output")
    return problems


def prepare_output(output: Path, clean: bool) -> str | None:
    """
    Why this exists:
        Refuse to mix a new export with old files.
    When to use:
        Before exporting.
    What to expect:
        None when the folder is ready, or a message saying why not.
    """
    if output.exists() and any(output.iterdir()):
        if not clean:
            return f"{output} is not empty. Use --clean to replace it."
        if not is_cleanable(output):
            return f"--clean only removes folders under {DIST_DIR}."
        shutil.rmtree(output)
    output.mkdir(parents=True, exist_ok=True)
    return None


def run_godot(godot_path: str, arguments: list[str], time_limit: int) -> tuple[str, int]:
    """
    Why this exists:
        Run one program and hand back its combined output and exit code.
    When to use:
        For the export and for the start check.
    What to expect:
        An exit code of -1 and the text so far when the time limit passes.
    """
    try:
        result = subprocess.run(
            [godot_path, *arguments],
            capture_output=True,
            text=True,
            encoding="utf-8",
            errors="replace",
            timeout=time_limit,
            check=False,
        )
    except subprocess.TimeoutExpired as expired:
        text = (expired.stdout or b"")
        if isinstance(text, bytes):
            text = text.decode("utf-8", errors="replace")
        return f"{text}\nTimed out after {time_limit} seconds.", -1
    return result.stdout + "\n" + result.stderr, result.returncode


def start_exported_program(output: Path) -> list[str]:
    """
    Why this exists:
        Prove that the exported program runs, which is what an export is for.
    When to use:
        After a good export.
    What to expect:
        A list of reasons the start failed, empty when it printed the ready line and no error.
    """
    console = output / CONSOLE_PROGRAM_NAME
    program = console if console.is_file() else output / PROGRAM_NAME
    text, code = run_godot(
        str(program), ["--headless", "--quit-after", str(QUIT_AFTER_FRAMES)], START_TIME_LIMIT_SECONDS
    )
    print(text)
    problems = find_problems(text)
    if code != 0:
        problems.append(f"The exported program exited with code {code}")
    return problems


def main() -> int:
    """Export, check the files, start the program, and return the exit code."""
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")  # type: ignore[attr-defined]
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=DEFAULT_OUTPUT)
    parser.add_argument("--clean", action="store_true")
    options = parser.parse_args()

    godot_path = os.environ.get("GODOT_PATH")
    if not godot_path:
        print("GODOT_PATH is not set. Point it at the Godot console program.")
        return 1
    output = options.output.resolve()
    refusal = prepare_output(output, options.clean)
    if refusal:
        print(refusal)
        return 1

    text, code = run_godot(
        godot_path,
        ["--headless", "--path", str(CLIENT_DIR), "--export-release", "Windows", str(output / PROGRAM_NAME)],
        EXPORT_TIME_LIMIT_SECONDS,
    )
    print(text)
    problems = find_export_problems(text, code, output)
    if not problems:
        problems = start_exported_program(output)
    if problems:
        print("EXPORT FAILED")
        for problem in problems:
            print(f"- {problem}")
        return 1
    print(f"Export passed: {output}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
