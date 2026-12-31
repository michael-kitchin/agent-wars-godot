"""Reads and checks ``shots.json``, the list of documentation pictures."""

from __future__ import annotations

import json
from dataclasses import dataclass
from pathlib import Path
from typing import Final

MANIFEST: Final[Path] = Path(__file__).with_name("shots.json")
KINDS: Final[tuple[str, ...]] = ("full", "crop", "transparent")
INPUTS: Final[tuple[str, ...]] = ("western-europe-match", "observed-match", "sample-battles", "sample-orders", "sample-service", "sample-recordings")


class ShotError(Exception):
    """A problem with a shot, named with the shot's file and never with a path under a profile."""


@dataclass(frozen=True)
class Shot:
    """Purpose: One picture of the manifest. When to use: Read by ``load_manifest``. Expected outcome: ``size`` is exact for full and transparent shots and a target for a crop."""

    file: str
    size: tuple[int, int]
    kind: str
    docshot: str
    inputs: tuple[str, ...]
    options: tuple[str, ...]
    padding: int
    window: tuple[int, int]


def load_manifest(path: Path = MANIFEST) -> list[Shot]:
    """Reads the manifest and checks that each file name is unique and each size, kind and input is valid."""
    try:
        data = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, ValueError) as error:
        raise ShotError("The shot manifest could not be read as JSON.") from error
    shots = [_read_shot(item) for item in data]
    seen: set[str] = set()
    for shot in shots:
        if shot.file in seen:
            raise ShotError(f"{shot.file}: the file name is used twice.")
        seen.add(shot.file)
    return shots


def _read_shot(item: dict) -> Shot:
    """Reads and checks one entry."""
    try:
        file = item["file"]
        size = _size(file, item["size"])
        kind = item["kind"]
        if kind not in KINDS:
            raise ShotError(f"{file}: the kind must be one of {', '.join(KINDS)}.")
        if not file.endswith(".png"):
            raise ShotError(f"{file}: the file must be a PNG.")
        inputs = tuple(item.get("inputs", []))
        for name in inputs:
            if name not in INPUTS:
                raise ShotError(f"{file}: the input {name} is unknown.")
        if not item["docshot"] and (kind != "full" or inputs):
            raise ShotError(f"{file}: a map proof shot, with no docshot name, must be a full window with no input.")
        window = _size(file, item["window"]) if "window" in item else size
        if kind == "full" and window != size:
            raise ShotError(f"{file}: only a crop or a transparent shot may have a window of another size.")
        return Shot(file, size, kind, item["docshot"], inputs, tuple(item.get("options", [])), int(item.get("padding", 0)), window)
    except (KeyError, TypeError) as error:
        raise ShotError("A manifest entry lacks a file, size, kind or docshot.") from error


def _size(file: str, value: list) -> tuple[int, int]:
    """Checks a width and height."""
    if len(value) != 2 or not all(isinstance(part, int) and part > 0 for part in value):
        raise ShotError(f"{file}: a size must be two positive whole numbers.")
    return value[0], value[1]
