"""What the Linux and Windows clean-machine checks share: the settings file, the line parsing and the scrubbed environment."""

from __future__ import annotations

import json
import os
import re
import tempfile
from pathlib import Path
from typing import Final

from tools.check_scene import ERROR_PREFIXES, READY_LINE, scratch_environment

# The Ubuntu packages that a clean container needs before the game and its host start, and what each one is for.
# The README's Linux section lists the same names in one apt line, and a unit test keeps the two in step.
LINUX_PACKAGES: Final[tuple[str, ...]] = ("libicu74", "libfontconfig1")
# Extra packages for ``--picture``: a virtual display and a software Vulkan driver, which a desktop already has.
LINUX_PICTURE_PACKAGES: Final[tuple[str, ...]] = (
    "xvfb",
    "xauth",
    "mesa-vulkan-drivers",
    "libxcursor1",
    "libxinerama1",
    "libxrandr2",
    "libxi6",
    "libxkbcommon0",
    "libgl1",
)
# Client output lines that print in a clean container and are harmless, matched by their exact text. Nothing is
# allowed today. A line goes here only with a comment that says why it is harmless, and never as a looser prefix rule.
ALLOWED_CLIENT_LINES: Final[tuple[str, ...]] = ()
SECRET_VARIABLES: Final[tuple[str, ...]] = (
    "AGENT_WARS_OPENROUTER_KEY",
    "AGENT_WARS_STAND_IN_KEY",
    "AGENT_WARS_MATCH_PASSWORD",
)
DEFAULT_MAP_ID: Final[str] = "western_europe"
MATCH_TURNS: Final[int] = 2
LISTENING_PATTERN: Final[re.Pattern[str]] = re.compile(r"Listening on port (\d+)")
MATCH_ENDED_LINE: Final[str] = "The match ended"
PASSED_LINE: Final[str] = "CLEAN CHECK PASSED"
FAILED_PREFIX: Final[str] = "CLEAN CHECK FAILED"
# The longest that a step may take. The limits only catch a hang, so they are minutes long.
LISTEN_TIME_LIMIT_SECONDS: Final[int] = 300
MATCH_TIME_LIMIT_SECONDS: Final[int] = 900
CLIENT_TIME_LIMIT_SECONDS: Final[int] = 120


def settings_text(map_id: str = DEFAULT_MAP_ID, turns: int = MATCH_TURNS) -> str:
    """
    Why this exists:
        Both checks start the dedicated host from the same settings: one human seat, one AI seat and a short match.
    When to use:
        Before the host starts.
    What to expect:
        JSON text with a free port (0), the map, ``turns`` turns and no key, password or path.
    """
    settings = {"port": 0, "map": map_id, "turns": turns, "seats": [{"kind": "human"}, {"kind": "ai"}]}
    return json.dumps(settings)


def parse_listening_port(text: str) -> int | None:
    """
    Why this exists:
        The host picks a free port and says which one in its output.
    When to use:
        On the host's output so far.
    What to expect:
        The port from the first ``Listening on port N`` line, or None when there is none yet.
    """
    match = LISTENING_PATTERN.search(text)
    return int(match.group(1)) if match else None


def without_dotnet(path_value: str) -> str:
    """
    Why this exists:
        A clean machine has no installed .NET, so no folder that holds a ``dotnet`` program may stay on the path.
    When to use:
        On the PATH text of the environment of the Windows check.
    What to expect:
        The path entries that hold neither ``dotnet`` nor ``dotnet.exe``, joined as before.
    """
    kept = [
        entry
        for entry in path_value.split(os.pathsep)
        if entry and not any((Path(entry) / name).is_file() for name in ("dotnet", "dotnet.exe"))
    ]
    return os.pathsep.join(kept)


def scrubbed_environment(root: Path, hide_dotnet: bool = True) -> dict[str, str]:
    """
    Why this exists:
        Run a program as it runs on a clean machine: its own profile folders, no secret and no installed .NET.
    When to use:
        For every process that a clean-machine check starts. Pass ``hide_dotnet=False`` when the process is only
        ``docker``: the container has no .NET of its own, and ``docker`` can share a folder with ``dotnet``, as both
        are in ``/usr/bin`` on GitHub's Ubuntu machines.
    What to expect:
        The current environment with the user folders under ``root``, the three secret variables and every
        ``DOTNET_ROOT*`` variable removed, and ``dotnet`` folders left out of ``PATH`` unless ``hide_dotnet`` is false.
    """
    environment = scratch_environment(root)
    for name in list(environment):
        if name in SECRET_VARIABLES or name.upper().startswith("DOTNET_ROOT"):
            del environment[name]
    for name in list(environment):
        if hide_dotnet and name.upper() == "PATH":
            environment[name] = without_dotnet(environment[name])
    return environment


def new_scratch_folder() -> Path:
    """A new empty folder under the system temporary folder, outside the repository. The caller removes it."""
    return Path(tempfile.mkdtemp(prefix="agent-wars-clean-"))


__all__ = [
    "ALLOWED_CLIENT_LINES",
    "ERROR_PREFIXES",
    "LINUX_PACKAGES",
    "LINUX_PICTURE_PACKAGES",
    "READY_LINE",
    "parse_listening_port",
    "scrubbed_environment",
    "settings_text",
    "without_dotnet",
]
