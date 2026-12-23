"""Run the Godot export command and cope with a Godot that stays idle after it has finished.

``tools.export_client`` calls it. It uses only the standard library.
"""

from __future__ import annotations

import re
import subprocess
import threading
import time
from pathlib import Path
from typing import Final

from tools.export_platforms import ExportPlatform

# How long Godot may stay idle after it printed that the export is done, before it is stopped. The .NET data folder is
# copied just after the last line, so the time counts from the later of that line and the last change in the export
# folder, and a slow copy is never cut short.
EXPORT_EXIT_GRACE_SECONDS: Final[int] = 60
ANSI_PATTERN: Final[re.Pattern[str]] = re.compile(r"\x1b\[[0-9;]*m")


def folder_signature(folder: Path) -> tuple[int, int, int]:
    """
    Why this exists:
        Tell whether Godot is still writing the export, which its output does not show once the last line is printed.
    When to use:
        By ``run_export``, while Godot runs after its finished line.
    What to expect:
        The number of files, their total size and the newest change time in nanoseconds. A file that vanishes while it
        is read is left out, and a missing folder is ``(0, 0, 0)``.
    """
    count = total = newest = 0
    for path in folder.rglob("*"):
        try:
            status = path.stat()
        except OSError:
            continue
        if path.is_file():
            count, total = count + 1, total + status.st_size
        newest = max(newest, status.st_mtime_ns)
    return count, total, newest


def is_idle(finished_at: float | None, last_change: float, now: float) -> bool:
    """
    Why this exists:
        Decide when a Godot that printed the finished line may be stopped, apart from the clock and the process.
    When to use:
        By ``run_export``, on each check.
    What to expect:
        True when the finished line was seen and neither it nor the last change in the export folder is newer than
        ``EXPORT_EXIT_GRACE_SECONDS``.
    """
    return finished_at is not None and now - max(finished_at, last_change) > EXPORT_EXIT_GRACE_SECONDS


def run_export(
    godot_path: str, arguments: list[str], platform: ExportPlatform, time_limit: int, output: Path
) -> tuple[str, int]:
    """
    Why this exists:
        A first export of a platform on a machine that has not made one before can leave Godot idle after it has
        printed that the export is done, so waiting for it to exit would fail a good export after ten minutes.
    When to use:
        For the export command.
    What to expect:
        The combined output and the exit code. When Godot printed the platform's finished line and then stayed
        running for ``EXPORT_EXIT_GRACE_SECONDS`` with no change in ``output``, the export folder, it is stopped and the
        code is 0, with a note in the text. The caller still checks the output's lines and the files. The code is -1
        when the time limit passes or the program cannot start.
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
    signature: tuple[int, int, int] | None = None
    last_change = started
    while code is None:
        try:
            code = process.wait(timeout=0.5)
        except subprocess.TimeoutExpired:
            now = time.monotonic()
            if finished_at:
                current = folder_signature(output)
                if current != signature:
                    signature, last_change = current, now
            if is_idle(finished_at[0] if finished_at else None, last_change, now):
                process.kill()
                process.wait()
                code, note = 0, "\nGodot stayed idle after the export finished and was stopped."
            elif now - started > time_limit:
                process.kill()
                process.wait()
                code, note = -1, f"\nTimed out after {time_limit} seconds."
    reader.join(timeout=30)
    return "".join(lines) + note, code
