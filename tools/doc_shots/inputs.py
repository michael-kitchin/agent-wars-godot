"""Makes the inputs that shots need, once per run, in the scratch folder."""

from __future__ import annotations

import os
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
BATTLE_FILES: Final[dict[str, tuple[str, list[str]]]] = {
    "sample-battles": ("two-humans-seen.sqlite", ["ai-seats=2,3"]),
}
"""The sample battle files that a shot opens, with the options that hand the extra human seats to the AI."""
LOCAL_MATCHES: Final[dict[str, tuple[str, str, int]]] = {
    "western-europe-match": ("human,ai,ai,ai", "western_europe", MATCH_TURNS),
    "observed-match": ("ai,ai,ai,ai", "western_europe", MATCH_TURNS),
}
"""Each local match input: its seats, its map and its turns. Scripted players play every seat, with no model and no key."""


def make_inputs(scratch: Path, names: set[str]) -> dict[str, list[str]]:
    """Makes each named input and returns the launch options that open it."""
    options: dict[str, list[str]] = {}
    for name in sorted(names):
        if name in LOCAL_MATCHES:
            options[name] = [f"load={_local_match(scratch, name)}"]
        elif name in BATTLE_FILES:
            options[name] = [f"load={_sample_battles(scratch) / BATTLE_FILES[name][0]}", *BATTLE_FILES[name][1]]
        elif name == "sample-orders":
            options[name] = [f"load={_sample_orders(scratch)}"]
        elif name == "sample-service":
            options[name] = [f"load={_sample_service(scratch)}"]
        elif name == "sample-recordings":
            options[name] = [f"recording={_sample_recording(scratch)}"]
        else:
            raise ShotError(f"The input {name} cannot be made yet.")
    return options


def _run(command: list[str], seconds: int, what: str, cwd: Path | None = None, env: dict[str, str] | None = None) -> subprocess.CompletedProcess[str]:
    """Runs a helper program and turns a missing program or a hang into a ``ShotError`` that names no path."""
    try:
        return subprocess.run(command, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=seconds, check=False, cwd=cwd, env=env)
    except subprocess.TimeoutExpired as error:
        raise ShotError(f"{what} did not finish in {seconds} seconds.") from error
    except OSError as error:
        raise ShotError(f"{what} could not be made: {command[0]} could not be started.") from error


def _local_match(scratch: Path, name: str) -> Path:
    """Plays a scripted match with the host console and returns the match file."""
    seats, map_id, turns = LOCAL_MATCHES[name]
    folder = scratch / "inputs" / name
    shutil.rmtree(folder, ignore_errors=True)
    matches, logs = folder / "matches", folder / "logs"
    matches.mkdir(parents=True, exist_ok=True)
    logs.mkdir(parents=True, exist_ok=True)
    if not HOST_PROGRAM.is_file():
        raise ShotError("The host console is not built. Run dotnet build first.")
    command = ["dotnet", str(HOST_PROGRAM), "local", "--seats", seats, "--map", map_id, "--turns", str(turns), "--seed", str(MATCH_SEED), "--matches", str(matches), "--logs", str(logs)]
    result = _run(command, 600, name)
    files = sorted(matches.glob("*.sqlite"))
    if result.returncode != 0 or len(files) != 1:
        raise ShotError(f"The input {name} could not be played: the host console exited with {result.returncode}.")
    return files[0]


def _sample_recording(scratch: Path) -> Path:
    """Writes the sample recordings with the Core test writer and returns the finished match's file."""
    folder = scratch / "inputs" / "sample-recordings"
    shutil.rmtree(folder, ignore_errors=True)
    folder.mkdir(parents=True, exist_ok=True)
    command = ["dotnet", "test", "AgentWars.Core.Tests", "--filter", "FullyQualifiedName~SampleRecordingTests"]
    environment = {**os.environ, "AGENT_WARS_SAMPLE_RECORDINGS": str(folder)}
    result = _run(command, 900, "the sample recordings", cwd=REPOSITORY_ROOT, env=environment)
    wanted = folder / "fog-on.agentwars"
    if result.returncode != 0 or not wanted.is_file():
        raise ShotError(f"The sample recordings could not be written: the test run exited with {result.returncode}.")
    return wanted


def _sample_battles(scratch: Path) -> Path:
    """Writes the sample battle files with the Host test writer, once, and returns their folder."""
    folder = scratch / "inputs" / "sample-battles"
    if (folder / "ai-only.sqlite").is_file():
        return folder
    shutil.rmtree(folder, ignore_errors=True)
    folder.mkdir(parents=True, exist_ok=True)
    command = ["dotnet", "test", "AgentWars.Host.Tests", "--filter", "FullyQualifiedName~SampleBattleMatchTests", "-p:BaseOutputPath=bin/alt/"]
    environment = {**os.environ, "AGENT_WARS_SAMPLE_BATTLES": str(folder)}
    result = _run(command, 1200, "the sample battle files", cwd=REPOSITORY_ROOT, env=environment)
    if result.returncode != 0 or not (folder / "ai-only.sqlite").is_file():
        raise ShotError(f"The sample battle files could not be written: the test run exited with {result.returncode}.")
    return folder


def _sample_orders(scratch: Path) -> Path:
    """Writes the sample order match with the Host test writer, once, and returns its file."""
    folder = scratch / "inputs" / "sample-orders"
    wanted = folder / "world-orders.sqlite"
    if wanted.is_file():
        return wanted
    shutil.rmtree(folder, ignore_errors=True)
    folder.mkdir(parents=True, exist_ok=True)
    command = ["dotnet", "test", "AgentWars.Host.Tests", "--filter", "FullyQualifiedName~SampleOrderMatchTests", "-p:BaseOutputPath=bin/alt/"]
    environment = {**os.environ, "AGENT_WARS_SAMPLE_ORDERS": str(folder)}
    result = _run(command, 1200, "the sample order match", cwd=REPOSITORY_ROOT, env=environment)
    if result.returncode != 0 or not wanted.is_file():
        raise ShotError(f"The sample order match could not be written: the test run exited with {result.returncode}.")
    return wanted


def _sample_service(scratch: Path) -> Path:
    """Writes the winter sample match with damaged units and service records with the Host test writer, once, and returns its file."""
    folder = scratch / "inputs" / "sample-service"
    wanted = folder / "unit-service.sqlite"
    if wanted.is_file():
        return wanted
    shutil.rmtree(folder, ignore_errors=True)
    folder.mkdir(parents=True, exist_ok=True)
    command = ["dotnet", "test", "AgentWars.Host.Tests", "--filter", "FullyQualifiedName~SampleServiceMatchTests", "-p:BaseOutputPath=bin/alt/"]
    environment = {**os.environ, "AGENT_WARS_SAMPLE_SERVICE": str(folder)}
    result = _run(command, 1200, "the sample service match", cwd=REPOSITORY_ROOT, env=environment)
    if result.returncode != 0 or not wanted.is_file():
        raise ShotError(f"The sample service match could not be written: the test run exited with {result.returncode}.")
    return wanted
