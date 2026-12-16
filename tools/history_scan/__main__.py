"""The command line of the history scan: ``python -m tools.history_scan``.

Exit codes: 0 with no unallowed finding, 1 with one or more, 2 for bad usage or an error. It never prints the text it
matched, never writes a file and never reads a commit's author or committer.
"""

from __future__ import annotations

import argparse
import os
import sys
from pathlib import Path
from typing import Final

from tools.history_scan import git_objects
from tools.history_scan.allowlist import DEFAULT_ALLOWLIST, AllowlistError, load_allowlist
from tools.history_scan.kinds import PersonalPatternError, load_personal_kinds
from tools.history_scan.scan import format_report, scan_repository

REPOSITORY_ROOT: Final[Path] = Path(__file__).resolve().parents[2]
PERSONAL_ENVIRONMENT_VARIABLE: Final[str] = "AGENT_WARS_PERSONAL_PATTERNS_FILE"
DEFAULT_PERSONAL_NAME: Final[str] = ".history-scan-personal.txt"


def find_personal_file(option: Path | None, repo: Path) -> Path | None:
    """The personal patterns file: the option, else the environment variable's file, else the default if it exists."""
    if option is not None:
        return option
    named = os.environ.get(PERSONAL_ENVIRONMENT_VARIABLE)
    if named:
        return Path(named)
    default = repo / DEFAULT_PERSONAL_NAME
    return default if default.is_file() else None


def run(argv: list[str] | None = None) -> int:
    """Scan and return the exit code. Errors are turned into fixed sentences by ``main``."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", type=Path, default=REPOSITORY_ROOT)
    parser.add_argument("--personal", type=Path, help="A file of personal patterns, one per line.")
    parser.add_argument("--allowlist", type=Path, default=DEFAULT_ALLOWLIST)
    options = parser.parse_args(argv)
    repo = options.repo.resolve()
    personal_file = find_personal_file(options.personal, repo)
    if personal_file is not None:
        if not personal_file.is_file():
            print("The personal patterns file does not exist.")
            return 2
        if git_objects.is_tracked(repo, personal_file):
            print("The personal patterns file is tracked by git. Untrack it and keep it out of the repository.")
            return 2
    try:
        personal = load_personal_kinds(personal_file)
    except PersonalPatternError as error:
        print(f"Line {error.line_number} of the personal patterns file is not a valid pattern.")
        return 2
    except UnicodeDecodeError:
        print("The personal patterns file is not UTF-8 text. Save it as UTF-8 and run the scan again.")
        return 2
    try:
        allowlist = load_allowlist(options.allowlist)
    except AllowlistError as error:
        print(f"Line {error.line_number} of the allowlist is not valid.")
        return 2
    result = scan_repository(repo, personal, allowlist)
    for line in format_report(result):
        print(line)
    return 1 if result.findings else 0


def main(argv: list[str] | None = None) -> int:
    """Run the scan. An unexpected error prints its type and a fixed sentence, because its text may hold scanned data."""
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")  # type: ignore[attr-defined]
    try:
        return run(argv)
    except SystemExit:
        raise
    except Exception as error:  # noqa: BLE001 - the message is withheld on purpose
        print(f"The scan failed with {type(error).__name__}. Its message is withheld because it could hold scanned text.")
        return 2


if __name__ == "__main__":
    sys.exit(main())
