"""Makes the inputs that shots need, once per run, in the scratch folder."""

from __future__ import annotations

import shutil
import subprocess
from pathlib import Path
from typing import Final

from tools.doc_shots.manifest import ShotError
from tools.repo_paths import REPOSITORY_ROOT

HOST_PROGRAM: Final[Path] = REPOSITORY_ROOT / "AgentWars.Host" / "bin" / "Debug" / "net10.0" / "AgentWars.Host.dll"
"""The built host console, which plays scripted matches. Run ``dotnet build`` first."""

MATCH_SEED: Final[int] = 7
MATCH_TURNS: Final[int] = 12
LOCAL_MATCHES: Final[dict[str, tuple[str, str]]] = {
    "western-europe-match": ("human,ai,ai,ai", "western_europe"),
    "observed-match": ("ai,ai,ai,ai", "western_europe"),
}
"""Each local match input: its seats and its map. Scripted players play every seat, with no model and no key."""


def make_inputs(scratch: Path, names: set[str]) -> dict[str, list[str]]:
    """Makes each named input and returns the launch options that open it."""
    options: dict[str, list[str]] = {}
    for name in sorted(names):
        if name not in LOCAL_MATCHES:
            raise ShotError(f"The input {name} cannot be made yet.")
        options[name] = [f"load={_local_match(scratch, name)}"]
    return options


def _local_match(scratch: Path, name: str) -> Path:
    """Plays a scripted match with the host console and returns the match file."""
    seats, map_id = LOCAL_MATCHES[name]
    folder = scratch / "inputs" / name
    shutil.rmtree(folder, ignore_errors=True)
    matches, logs = folder / "matches", folder / "logs"
    matches.mkdir(parents=True, exist_ok=True)
    logs.mkdir(parents=True, exist_ok=True)
    if not HOST_PROGRAM.is_file():
        raise ShotError("The host console is not built. Run dotnet build first.")
    command = ["dotnet", str(HOST_PROGRAM), "local", "--seats", seats, "--map", map_id, "--turns", str(MATCH_TURNS), "--seed", str(MATCH_SEED), "--matches", str(matches), "--logs", str(logs)]
    result = subprocess.run(command, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=600, check=False)
    files = sorted(matches.glob("*.sqlite"))
    if result.returncode != 0 or len(files) != 1:
        raise ShotError(f"The input {name} could not be played: the host console exited with {result.returncode}.")
    return files[0]
