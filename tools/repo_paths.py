"""Names the repository folders that the command line tools share.

Purpose: Computes the repository root once, and names the folder of the generated packs and the default folder of the raw map data, so that no tool repeats them.
When to use: Import it from a tool that runs as a module, such as ``python -m tools.export_client``. A script that runs by file name, such as ``tools/check_scene.py``, cannot import it.
Expected outcome: ``REPOSITORY_ROOT`` is the folder above ``tools``, whatever the current folder is.
Exceptions: None. The constants hold paths and read nothing from the disk.
"""

from __future__ import annotations

from pathlib import Path
from typing import Final

REPOSITORY_ROOT: Final[Path] = Path(__file__).resolve().parents[1]
"""The repository's top folder, found from this file and not from the current folder."""

GENERATED_ROOT: Final[Path] = REPOSITORY_ROOT / "data" / "generated"
"""The folder of the committed map packs and their ``SHA256SUMS`` file."""

DEFAULT_DATA_ROOT: Final[Path] = Path("F:/Data")
"""The owner's folder of raw map sources, which a ``--data-root`` option overrides."""
