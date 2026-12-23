"""Run the Godot export command and cope with a Godot that stays idle after it has finished.

``tools.export_client`` calls it. It uses only the standard library.
"""

from __future__ import annotations

import re
import subprocess
import threading
import time
from typing import Final

from tools.export_platforms import ExportPlatform

# How long Godot may stay idle after it printed that the export is done, before it is stopped. The export has then
# written every file, but the .NET data folder is copied just after the last line, so this is more than a copy takes.
EXPORT_EXIT_GRACE_SECONDS: Final[int] = 60
ANSI_PATTERN: Final[re.Pattern[str]] = re.compile(r"\x1b\[[0-9;]*m")


def run_export(godot_path: str, arguments: list[str], platform: ExportPlatform, time_limit: int) -> tuple[str, int]:
    """
    Why this exists:
        A first export of a platform on a machine that has not made one before can leave Godot idle after it has
        printed that the export is done, so waiting for it to exit would fail a good export after ten minutes.
    When to use:
        For the export command.
    What to expect:
        The combined output and the exit code. When Godot printed the platform's finished line and then stayed
        running for ``EXPORT_EXIT_GRACE_SECONDS`` it is stopped and the code is 0, with a note in the text. The code is
        -1 when the time limit passes or the program cannot start.
    """
    try:
        process = subprocess.Popen(  # noqa: S603 - the program is the one that GODOT_PATH names
            [godot_path, *arguments],
            stdout=subprocess.PIPE,
            stderr=subprocess.STDOUT,
            text=True,
            encoding="utf-8",
            errors="replace",
        )
    except OSError as error:
        return f"Could not start {godot_path}: {error}", -1
    lines: list[str] = []
    finished_at: list[float] = []

    def read_lines() -> None:
        assert process.stdout is not None
        for line in process.stdout:
            lines.append(line)
            if not finished_at and ANSI_PATTERN.sub("", line).strip() == platform.finished_line:
                finished_at.append(time.monotonic())

    reader = threading.Thread(target=read_lines, daemon=True)
    reader.start()
    started = time.monotonic()
    note = ""
    code: int | None = None
    while code is None:
        try:
            code = process.wait(timeout=0.5)
        except subprocess.TimeoutExpired:
            now = time.monotonic()
            if finished_at and now - finished_at[0] > EXPORT_EXIT_GRACE_SECONDS:
                process.kill()
                process.wait()
                code, note = 0, "\nGodot stayed idle after the export finished and was stopped."
            elif now - started > time_limit:
                process.kill()
                process.wait()
                code, note = -1, f"\nTimed out after {time_limit} seconds."
    reader.join(timeout=30)
    return "".join(lines) + note, code
