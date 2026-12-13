"""Choose which elevation tiles a map's pack covers."""

from __future__ import annotations

import logging
import math
from collections.abc import Sequence
from dataclasses import dataclass
from typing import Final

import h3

from tools.basemap_pipeline.region_extent import align_longitude_to_reference, map_extent_box_for_hexes
from tools.basemap_pipeline.web_mercator import MAX_MERCATOR_LAT_DEG, lonlat_to_tile
from tools.terrain_pipeline.logging_utils import TRACE_LEVEL

LOGGER = logging.getLogger(__name__)

# Share of a strategic camera box's width and height that the strategic tiles add on each side.
STRATEGIC_MARGIN: Final = 0.08
# Share of a strategic cell's box that the battle tiles add on each side.
BATTLE_MARGIN: Final = 0.35
# A cell box wider than this takes every column of its rows.
WIDE_CELL_DEG: Final = 180.0
# Tile zooms for each strategic resolution: (strategic zoom, battle zoom).
_ZOOMS: Final = {1: (5, 6), 2: (5, 7), 3: (6, 8)}


@dataclass(frozen=True)
class ElevationZooms:
    """
    Why this exists:
        Name the two tile zooms a map's pack stores.
    When to use:
        When choosing tiles and when writing a manifest.
    What to expect:
        ``battle`` is finer than ``strategic``.
    """

    # Zoom of the strategic map's tiles.
    strategic: int
    # Zoom of the battle tiles.
    battle: int


def zooms_for(resolution: int) -> ElevationZooms:
    """
    Why this exists:
        Keep each hex about the same number of pixels wide on every map.
    When to use:
        With a map's strategic H3 resolution.
    What to expect:
        1 gives 5 and 6, 2 gives 5 and 7, and 3 gives 6 and 8.
    Exceptions:
        ``ValueError`` for any other resolution.
    """

    if resolution not in _ZOOMS:
        raise ValueError(f"no elevation zooms for resolution {resolution}")
    strategic, battle = _ZOOMS[resolution]
    return ElevationZooms(strategic, battle)


def tiles_for_box(west: float, south: float, east: float, north: float, zoom: int, every_column: bool = False) -> set[tuple[int, int]]:
    """
    Why this exists:
        Turn a box that may run past 180 degrees into tiles, wrapping the columns.
    When to use:
        For strategic and battle tiles.
    What to expect:
        Column and row pairs. Latitudes are clamped to the Mercator limit. A box 360 degrees wide or more,
        or ``every_column``, takes every column of its rows.
    """

    count = 2**zoom
    lat_south = max(-MAX_MERCATOR_LAT_DEG, min(MAX_MERCATOR_LAT_DEG, south))
    lat_north = max(-MAX_MERCATOR_LAT_DEG, min(MAX_MERCATOR_LAT_DEG, north))
    _, row_min = lonlat_to_tile(0.0, lat_north, zoom)
    _, row_max = lonlat_to_tile(0.0, lat_south, zoom)
    if every_column or east - west >= 360.0:
        columns: set[int] = set(range(count))
    else:
        first = math.floor((west + 180.0) / 360.0 * count)
        last = math.floor((east + 180.0) / 360.0 * count)
        columns = {column % count for column in range(first, last + 1)}
    return {(column, row) for column in columns for row in range(row_min, row_max + 1)}


def all_tiles(zoom: int) -> set[tuple[int, int]]:
    """
    Why this exists:
        Name every tile of a zoom for the global map.
    When to use:
        For both zooms of the global pack.
    What to expect:
        ``4 ** zoom`` pairs.
    """

    count = 2**zoom
    return {(column, row) for column in range(count) for row in range(count)}


def strategic_tiles(cells: Sequence[str] | None, zoom: int) -> set[tuple[int, int]]:
    """
    Why this exists:
        Cover what the strategic camera can see, with a margin for raised ground.
    When to use:
        For the strategic zoom. ``None`` means the global map.
    What to expect:
        Every tile for the global map. For a region, every tile that touches its camera box grown by 8%
        of its width and height on each side.
    Exceptions:
        ``ValueError`` when a region has no cells.
    """

    if cells is None:
        return all_tiles(zoom)
    box = map_extent_box_for_hexes(list(cells))
    if box is None:
        raise ValueError("a region needs at least one cell")
    width = box.east - box.west
    height = box.north - box.south
    return tiles_for_box(
        box.west - width * STRATEGIC_MARGIN,
        box.south - height * STRATEGIC_MARGIN,
        box.east + width * STRATEGIC_MARGIN,
        box.north + height * STRATEGIC_MARGIN,
        zoom,
    )


def battle_tiles(cells: Sequence[str] | None, zoom: int) -> set[tuple[int, int]]:
    """
    Why this exists:
        Cover every battle that can open from a strategic cell, margin cells included.
    When to use:
        For the battle zoom. ``None`` means the global map.
    What to expect:
        Every tile for the global map. For a region, for each cell the tiles under its boundary box
        aligned to its center and grown by 35% on each side. A cell that holds a pole, or whose box is
        wider than 180 degrees, takes every column of its rows.
    """

    if cells is None:
        return all_tiles(zoom)
    tiles: set[tuple[int, int]] = set()
    for cell in cells:
        tiles |= _cell_tiles(cell, zoom)
    LOGGER.log(TRACE_LEVEL, "battle_tiles zoom=%s tiles=%s.", zoom, len(tiles))
    return tiles


def _cell_tiles(cell: str, zoom: int) -> set[tuple[int, int]]:
    """
    Why this exists:
        Work out the battle tiles of one strategic cell.
    When to use:
        From ``battle_tiles``.
    What to expect:
        The tiles under the grown, center-aligned box of the cell.
    """

    center_lat, center_lng = h3.cell_to_latlng(cell)
    boundary = h3.cell_to_boundary(cell)
    longitudes = [align_longitude_to_reference(lng, center_lng) for _, lng in boundary]
    latitudes = [lat for lat, _ in boundary]
    west, east = min(longitudes), max(longitudes)
    south, north = min(latitudes), max(latitudes)
    width = east - west
    holds_pole = h3.latlng_to_cell(90.0, 0.0, h3.get_resolution(cell)) == cell or h3.latlng_to_cell(-90.0, 0.0, h3.get_resolution(cell)) == cell
    if holds_pole:
        south = -90.0 if center_lat < 0 else south
        north = 90.0 if center_lat > 0 else north
    return tiles_for_box(
        west - width * BATTLE_MARGIN,
        south - (north - south) * BATTLE_MARGIN,
        east + width * BATTLE_MARGIN,
        north + (north - south) * BATTLE_MARGIN,
        zoom,
        every_column=holds_pole or width > WIDE_CELL_DEG,
    )
