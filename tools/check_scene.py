"""Load check for the Agent Wars Godot client.

Godot exits with code 0 even when a script throws or cannot be loaded, so this
script runs the client headless for a short time and reads its output instead.
"""

import os
import subprocess
import sys
import tempfile
from pathlib import Path
from typing import Final

CLIENT_DIR: Final[Path] = Path(__file__).resolve().parent.parent / "AgentWars.Godot"
QUIT_AFTER_FRAMES: Final[int] = 120
TIME_LIMIT_SECONDS: Final[int] = 60
READY_LINE: Final[str] = "Agent Wars client ready with AgentWars.Host"
ERROR_PREFIXES: Final[tuple[str, ...]] = (
    "ERROR:",
    "SCRIPT ERROR:",
    "USER ERROR:",
    "WARNING:",
    "USER WARNING:",
)


def find_problems(output: str) -> list[str]:
    """Return the reasons the combined output shows a failed load."""
    problems = [
        f"Error line: {line.strip()}"
        for line in output.splitlines()
        if line.strip().startswith(ERROR_PREFIXES)
    ]
    if READY_LINE not in output:
        problems.append(f"Missing line: {READY_LINE}")
    return problems


def scratch_environment(root: Path) -> dict[str, str]:
    """Return the environment with every user data folder moved under root.

    Godot keeps the client's settings, remembered key and last game in the user's
    own profile. A load check must neither read nor change them, and a remembered
    key would make the client ask the real model service for its model list.
    """
    environment = dict(os.environ)
    for name in ("APPDATA", "LOCALAPPDATA", "HOME", "XDG_DATA_HOME", "XDG_CONFIG_HOME", "XDG_CACHE_HOME"):
        folder = root / name
        folder.mkdir(parents=True, exist_ok=True)
        environment[name] = str(folder)
    return environment


def main() -> int:
    """Run the client headless, print its output, and return the exit code."""
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")  # type: ignore[attr-defined]
    godot_path = os.environ.get("GODOT_PATH")
    if not godot_path:
        print("GODOT_PATH is not set. Point it at the Godot console program.")
        return 1

    command = [godot_path, "--headless", "--path", str(CLIENT_DIR), "--quit-after", str(QUIT_AFTER_FRAMES)]
    try:
        with tempfile.TemporaryDirectory(prefix="agent-wars-check-") as scratch:
            result = subprocess.run(
                command,
                capture_output=True,
                text=True,
                encoding="utf-8",
                errors="replace",
                timeout=TIME_LIMIT_SECONDS,
                check=False,
                env=scratch_environment(Path(scratch)),
            )
    except OSError as error:
        print(f"Could not start GODOT_PATH ({godot_path}): {error}")
        return 1
    except subprocess.TimeoutExpired as expired:
        # Whatever was captured before the limit usually shows why the run hung.
        print(expired.stdout or "")
        print(expired.stderr or "")
        print(f"Godot did not finish within {TIME_LIMIT_SECONDS} seconds.")
        return 1

    print(result.stdout)
    print(result.stderr)
    problems = find_problems(result.stdout + "\n" + result.stderr)
    if result.returncode != 0:
        problems.append(f"Godot exited with code {result.returncode}")
    if problems:
        print("LOAD CHECK FAILED")
        for problem in problems:
            print(f"- {problem}")
        return 1
    print("Load check passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
