"""The platforms that the client is exported for, and what each export holds.

Nothing here runs Godot. ``tools.export_client``, ``tools.release_package``, ``tools.release_archive`` and
``tools.clean_machine`` read this table, so that the name of a program or a folder is written down once.
"""

from __future__ import annotations

import sys
from dataclasses import dataclass
from typing import Final


@dataclass(frozen=True)
class ExportPlatform:
    """
    Why this exists:
        Hold every per-platform fact of an export in one place: the preset, the files Godot writes, the data
        folders it makes, the archive that a download is written to and which files must be executable.
    When to use:
        Get one from ``platform_for`` and pass it to the export, the package and the clean-machine tools.
    What to expect:
        An immutable value. The paths use forward slashes and are relative to the export folder.
    """

    key: str
    preset: str
    # The file that Godot is asked to write. For macOS it is a zip that holds the whole app.
    export_file: str
    # The game program, relative to the export folder (inside the zip for macOS).
    program: str
    # The pack file of the program, relative to the export folder (inside the zip for macOS).
    pack_file: str
    # The data folders of the .NET runtime and the host, as a pattern relative to the export folder.
    data_folder_glob: str
    # How many data folders the export has: a universal macOS app has one for each architecture.
    data_folder_count: int
    # The host program inside each data folder.
    host_program: str
    # The end of the download's file name, after ``AgentWars-<version>-``.
    archive_suffix: str
    # The ``sys.platform`` that can start the exported program on this machine, or None when none can.
    runs_on: str | None
    # Patterns, relative to the download's top folder, that get Unix mode 0755 in a tar. Empty when the archive keeps
    # the modes that Godot wrote.
    executables: tuple[str, ...]
    # The last progress line that Godot prints when the export is done. It may stay idle after that, on a machine
    # that has not exported this platform before.
    finished_line: str
    # Export output lines that start with WARNING: or ERROR: and are harmless, matched by their exact text. A line
    # that is not listed fails the export.
    allowed_warnings: tuple[str, ...] = ()

    @property
    def zipped_export(self) -> bool:
        """True when Godot writes a zip that holds the program, as it does for macOS."""
        return self.export_file.endswith(".zip")

    @property
    def runs_here(self) -> bool:
        """True when this machine can start the exported program."""
        return self.runs_on is not None and sys.platform == self.runs_on


WINDOWS: Final[ExportPlatform] = ExportPlatform(
    key="windows",
    preset="Windows",
    export_file="AgentWars.exe",
    program="AgentWars.exe",
    pack_file="AgentWars.pck",
    data_folder_glob="data_*",
    data_folder_count=1,
    host_program="AgentWars.Host.exe",
    archive_suffix="windows-x86_64.zip",
    runs_on="win32",
    executables=(),
    finished_line="[ DONE ] savepack",
)
# Godot writes no WARNING line for this export, so nothing is allowed.
LINUX: Final[ExportPlatform] = ExportPlatform(
    key="linux",
    preset="Linux",
    export_file="AgentWars.x86_64",
    program="AgentWars.x86_64",
    pack_file="AgentWars.pck",
    data_folder_glob="data_*",
    data_folder_count=1,
    host_program="AgentWars.Host",
    archive_suffix="linux-x86_64.tar.gz",
    runs_on=None,
    # An export made on Windows has no Unix modes, so the archive sets them from these patterns.
    executables=("AgentWars.x86_64", "data_*/AgentWars.Host", "data_*/createdump", "data_*/*.so"),
    finished_line="[ DONE ] savepack",
)
# Godot names the app after the project ("Agent Wars", with a space) and keeps the Unix modes in its zip. The only
# line that it prints about signing, "Entitlements Modified: ...", does not start with WARNING, so nothing is allowed.
MACOS: Final[ExportPlatform] = ExportPlatform(
    key="macos",
    preset="macOS",
    export_file="AgentWars.zip",
    program="Agent Wars.app/Contents/MacOS/Agent Wars",
    pack_file="Agent Wars.app/Contents/Resources/Agent Wars.pck",
    data_folder_glob="Agent Wars.app/Contents/Resources/data_*",
    data_folder_count=2,
    host_program="AgentWars.Host",
    archive_suffix="macos-universal.zip",
    runs_on=None,
    executables=(),
    finished_line="[ DONE ] export",
)

PLATFORMS: Final[tuple[ExportPlatform, ...]] = (WINDOWS, LINUX, MACOS)


def platform_for(key: str) -> ExportPlatform:
    """
    Why this exists:
        Turn the ``--platform`` text into the platform's facts, with one clear refusal for a typo.
    When to use:
        On the command line's value.
    What to expect:
        The platform. ``ValueError`` names the known keys when ``key`` is none of them.
    """
    for platform in PLATFORMS:
        if platform.key == key:
            return platform
    known = ", ".join(platform.key for platform in PLATFORMS)
    raise ValueError(f"Unknown platform '{key}'. Use one of: {known}.")
