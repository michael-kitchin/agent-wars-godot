"""Runs the Godot client once for one shot, with scratch profile folders."""

from __future__ import annotations

import json
import os
import subprocess
import time
from pathlib import Path
from typing import Final

from tools.check_scene import ERROR_PREFIXES, scratch_environment
from tools.doc_shots.manifest import Shot, ShotError
from tools.repo_paths import REPOSITORY_ROOT

CLIENT: Final[Path] = REPOSITORY_ROOT / "AgentWars.Godot"
TIME_LIMIT_SECONDS: Final[int] = 600
"""Only catches a hang. A shot takes under a minute."""


def find_errors(output: str) -> list[str]:
    """Returns the lines of Godot's output that report an error. Warnings from the engine do not fail a shot."""
    prefixes = tuple(prefix for prefix in ERROR_PREFIXES if "WARNING" not in prefix)
    return [line.strip() for line in output.splitlines() if line.strip().startswith(prefixes)]


def redact(text: str, roots: list[Path]) -> str:
    """Replaces every given folder in the text with a placeholder, so no path leaves the tool."""
    for root in roots:
        for form in {str(root), root.as_posix()}:
            text = text.replace(form, "<folder>")
    return text.replace(str(Path.home()), "~").replace(Path.home().as_posix(), "~")


def matches_option(options: list[str], folder: Path) -> list[str]:
    """Returns the option that keeps a shot's match files in the folder, or nothing when the shot writes none.

    The client's default matches folder does not follow the scratch profile: the system finds the local application data
    folder without the environment. A loaded file is copied into that folder and a started or hosted match is written there.
    """
    writes = any(option.startswith(("load=", "match=")) or option == "host=on" for option in options)
    return [f"matches={folder}"] if writes else []


def run_client(shot: Shot, scratch: Path, picture: Path, extra_options: list[str]) -> None:
    """Starts the client for the shot and checks its output. Raises ``ShotError`` with the shot's file name."""
    godot = os.environ.get("GODOT_PATH")
    if not godot:
        raise ShotError("GODOT_PATH is not set. Point it at the Godot console program.")
    profile = scratch / "profiles" / shot.file
    options = [*shot.options, *extra_options]
    # A shot with no docshot name is a picture of the map proof, such as a close view of weather, which takes the window as it is.
    staged = [f"docshot={shot.docshot}"] if shot.docshot else []
    command = [
        godot, "--path", str(CLIENT), "--resolution", f"{shot.window[0]}x{shot.window[1]}", "--",
        *staged, f"screenshot={picture}", *options, *matches_option(options, scratch / "matches-of-shots" / shot.file),
    ]
    start = time.monotonic()
    try:
        result = subprocess.run(command, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=TIME_LIMIT_SECONDS, check=False, env=scratch_environment(profile))
    except subprocess.TimeoutExpired as error:
        raise ShotError(f"{shot.file}: the client did not finish in {TIME_LIMIT_SECONDS} seconds.") from error
    except OSError as error:
        raise ShotError(f"{shot.file}: the client could not be started.") from error
    errors = find_errors(result.stdout + "\n" + result.stderr)
    if errors:
        text = redact(errors[0], [scratch, REPOSITORY_ROOT])
        raise ShotError(f"{shot.file}: the client reported an error: {text}")
    if result.returncode != 0:
        raise ShotError(f"{shot.file}: the client exited with {result.returncode}.")
    if not shot.docshot and picture.is_file():
        picture.with_name(picture.name + ".json").write_text(json.dumps({"crop": None, "window": list(shot.window)}), encoding="utf-8")
    if not picture.is_file() or not picture.with_name(picture.name + ".json").is_file():
        raise ShotError(f"{shot.file}: the client saved no picture or no crop rectangle.")
    print(f"  {shot.file}: client done in {time.monotonic() - start:.0f} s")
