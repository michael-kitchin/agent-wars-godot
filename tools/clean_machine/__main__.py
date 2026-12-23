"""The command line: ``python -m tools.clean_machine linux|windows --download <archive or export folder>``."""

from __future__ import annotations

import argparse
import sys
from pathlib import Path

from tools.clean_machine.linux import DEFAULT_NAME_PREFIX, run_linux_check
from tools.clean_machine.windows import run_windows_check


def build_parser() -> argparse.ArgumentParser:
    """The command line's options."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("platform", choices=("linux", "windows"))
    parser.add_argument("--download", type=Path, required=True, help="A download archive, or an export folder for development.")
    parser.add_argument("--name-prefix", default=DEFAULT_NAME_PREFIX, help="Linux only: the start of the container's name. Default: %(default)s.")
    parser.add_argument("--keep-image", action="store_true", help="Linux only: keep the Ubuntu image that this run pulled.")
    parser.add_argument("--picture", action="store_true", help="Linux only: also draw a picture with a virtual display and a software Vulkan driver.")
    return parser


def main(argv: list[str] | None = None) -> int:
    """Run the chosen check and return its exit code."""
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")  # type: ignore[attr-defined]
    options = build_parser().parse_args(argv)
    if not options.download.exists():
        print("The download was not found.")
        return 1
    if options.platform == "linux":
        try:
            return run_linux_check(options.download, options.name_prefix, options.keep_image, options.picture)
        except ValueError as error:
            print(error)
            return 1
    return run_windows_check(options.download)


if __name__ == "__main__":
    sys.exit(main())
