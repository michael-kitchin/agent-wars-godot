"""Cuts a picture out of a saved window, with the rectangle that the client wrote."""

from __future__ import annotations

import json
from pathlib import Path

from PIL import Image

from tools.doc_shots.manifest import Shot, ShotError


def read_sidecar(path: Path, shot: Shot) -> tuple[tuple[int, int, int, int] | None, tuple[int, int]]:
    """Reads ``<picture>.json``: the crop rectangle (or None for the whole window) and the window size."""
    try:
        data = json.loads(path.read_text(encoding="utf-8"))
        crop = data["crop"]
        window = data["window"]
        return (None if crop is None else (crop[0], crop[1], crop[2], crop[3])), (window[0], window[1])
    except (OSError, ValueError, KeyError, IndexError, TypeError) as error:
        raise ShotError(f"{shot.file}: the crop rectangle file is missing or damaged.") from error


def make_picture(window: Image.Image, crop: tuple[int, int, int, int] | None, shot: Shot) -> Image.Image:
    """Returns the shot's picture from the saved window, and checks its size by the shot's kind.

    A full or transparent shot must have the manifest's exact size. A crop's size is the reference's, a target only:
    the rectangle must not be empty and must lie inside the window.
    """
    if shot.kind != "crop":
        if crop is not None:
            raise ShotError(f"{shot.file}: a {shot.kind} shot must not have a crop rectangle.")
        if window.size != shot.size:
            raise ShotError(f"{shot.file}: the window is {window.size[0]}x{window.size[1]}, not the {shot.size[0]}x{shot.size[1]} the manifest asks for.")
        return window.copy()
    if crop is None:
        raise ShotError(f"{shot.file}: the client wrote no crop rectangle.")
    x, y, width, height = crop
    if width <= 0 or height <= 0:
        raise ShotError(f"{shot.file}: the crop rectangle is empty.")
    if x < 0 or y < 0 or x + width > window.width or y + height > window.height:
        raise ShotError(f"{shot.file}: the crop rectangle lies outside the window.")
    pad = shot.padding
    left, top = max(0, x - pad), max(0, y - pad)
    right, bottom = min(window.width, x + width + pad), min(window.height, y + height + pad)
    return window.crop((left, top, right, bottom))
