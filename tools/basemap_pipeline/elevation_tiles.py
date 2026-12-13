"""Encode and decode one 256 by 256 elevation tile, the same layout that the C# client reads."""

from __future__ import annotations

import logging
from typing import Final

import numpy as np

from tools.basemap_pipeline.web_mercator import TILE_SIZE_PX
from tools.terrain_pipeline.logging_utils import TRACE_LEVEL

LOGGER = logging.getLogger(__name__)

# Pixels in one tile.
PIXEL_COUNT: Final = TILE_SIZE_PX * TILE_SIZE_PX
# Bytes of the packed water mask, one bit for each pixel.
MASK_BYTES: Final = PIXEL_COUNT // 8
# Bytes of one tile before compression: low bytes, high bytes and the mask.
PAYLOAD_BYTES: Final = PIXEL_COUNT * 2 + MASK_BYTES
# Smallest and largest height a tile stores, in whole meters.
MIN_HEIGHT: Final = -32768
MAX_HEIGHT: Final = 32767


def encode_tile(heights: np.ndarray, water: np.ndarray) -> bytes:
    """
    Why this exists:
        Store one tile of heights and water in a form that deflates well.
    When to use:
        For each tile that a pack stores.
    What to expect:
        Exactly 139,264 bytes. The low byte of each delta comes first, row by row from the north-west,
        then the high byte of each delta, then the water mask packed highest bit first, 1 for water.
        A delta is the height minus the one to its left, or minus the one above in the first column,
        and the first pixel's delta is its own height. Deltas wrap at 16 bits.
    Exceptions:
        ``ValueError`` for a wrong shape or a height outside the signed 16-bit range.
    """

    shape = (TILE_SIZE_PX, TILE_SIZE_PX)
    if heights.shape != shape or water.shape != shape:
        raise ValueError(f"a tile is {shape}, got heights {heights.shape} and water {water.shape}")
    values = heights.astype(np.int64)
    if values.min() < MIN_HEIGHT or values.max() > MAX_HEIGHT:
        raise ValueError("a height is outside the signed 16-bit range")
    delta = np.empty(shape, dtype=np.int64)
    delta[:, 1:] = values[:, 1:] - values[:, :-1]
    delta[0, 0] = values[0, 0]
    delta[1:, 0] = values[1:, 0] - values[:-1, 0]
    wrapped = (delta & 0xFFFF).astype(np.uint16).reshape(-1)
    low = (wrapped & 0xFF).astype(np.uint8)
    high = (wrapped >> 8).astype(np.uint8)
    mask = np.packbits(water.astype(bool).reshape(-1))
    LOGGER.log(TRACE_LEVEL, "encode_tile water=%s.", int(water.sum()))
    return low.tobytes() + high.tobytes() + mask.tobytes()


def decode_tile(payload: bytes) -> tuple[np.ndarray, np.ndarray]:
    """
    Why this exists:
        Read a tile back for tests, and for any tool that checks a pack.
    When to use:
        On the bytes of one ``z/x/y.bin`` member after it is inflated.
    What to expect:
        A signed 16-bit height array and a boolean water array, both 256 by 256.
    Exceptions:
        ``ValueError`` when the payload is not 139,264 bytes long.
    """

    if len(payload) != PAYLOAD_BYTES:
        raise ValueError(f"a tile payload is {PAYLOAD_BYTES} bytes, got {len(payload)}")
    raw = np.frombuffer(payload, dtype=np.uint8)
    low = raw[:PIXEL_COUNT].astype(np.int64)
    high = raw[PIXEL_COUNT : 2 * PIXEL_COUNT].astype(np.int64)
    delta = (low | (high << 8)).reshape(TILE_SIZE_PX, TILE_SIZE_PX)
    delta = ((delta + 32768) & 0xFFFF) - 32768
    first_column = ((np.cumsum(delta[:, 0]) + 32768) & 0xFFFF) - 32768
    rows = delta.copy()
    rows[:, 0] = first_column
    heights = ((np.cumsum(rows, axis=1) + 32768) & 0xFFFF) - 32768
    water = np.unpackbits(raw[2 * PIXEL_COUNT :]).reshape(TILE_SIZE_PX, TILE_SIZE_PX).astype(bool)
    return heights.astype(np.int16), water
