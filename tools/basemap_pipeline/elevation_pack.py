"""Write the elevation tiles of one map into a pack of deflated zips."""

from __future__ import annotations

import hashlib
import json
import logging
import zipfile
from collections.abc import Sequence
from dataclasses import dataclass
from pathlib import Path
from typing import Final

import numpy as np
import rasterio
from rasterio.enums import Resampling

from tools.basemap_pipeline.basemap_settings import DEFAULT_SETTINGS
from tools.basemap_pipeline.dem_source import read_dem_3857
from tools.basemap_pipeline.elevation_coverage import ElevationZooms, battle_tiles, strategic_tiles
from tools.basemap_pipeline.elevation_tiles import MAX_HEIGHT, MIN_HEIGHT, encode_tile
from tools.basemap_pipeline.pack_writer import sources_hash, write_stored_zip
from tools.basemap_pipeline.tile_partitions import ancestor_key
from tools.basemap_pipeline.water_coverage import load_water_layers_3857, water_coverage
from tools.basemap_pipeline.web_mercator import MAX_MERCATOR_LAT_DEG, LonLatBox, TileBlock, latitude_of_y
from tools.terrain_pipeline.logging_utils import TRACE_LEVEL

LOGGER = logging.getLogger(__name__)

# Version of the manifest and tile layout.
SCHEMA_VERSION: Final = "1.0.0"
# Tiles along each side of one block that is processed together.
BLOCK_TILES: Final = 4
# A pixel is water when at least this share of it is.
WATER_SHARE: Final = 0.5
# Blocks whose south edge is below this latitude read the filled 30-arc-second raster at any zoom.
FILL_LATITUDE: Final = -55.0
# Highest zoom that reads the 30-arc-second raster in place of the finer mosaic.
COARSE_SOURCE_MAX_ZOOM: Final = 6
# Largest partition zip, in bytes. GitHub refuses files above 100 MB.
MAX_PARTITION_BYTES: Final = 95 * 1000 * 1000
# Name of the manifest member and of its zip.
MANIFEST_NAME: Final = "elevation_pack.json"


@dataclass(frozen=True)
class ElevationPackRequest:
    """
    Why this exists:
        Keep the inputs of one pack inside the parameter limit.
    When to use:
        When calling ``write_elevation_pack``.
    What to expect:
        ``cells`` is None for the global map. ``source_paths`` feed the sources hash.
    """

    # ``global`` or a region id.
    map_id: str
    # Strategic cells of a region, or None for the global map.
    cells: tuple[str, ...] | None
    # The map's two tile zooms.
    zooms: ElevationZooms
    # The 30-arc-second raster with its polar gap filled.
    world_dem: Path
    # The 7.5-arc-second mosaic.
    fine_dem: Path
    # Folder that holds the Natural Earth shapefiles.
    data_root: Path
    # Folder for the water caches.
    work_dir: Path
    # Folder that receives the zips.
    output_dir: Path
    # Files whose names and sizes form the sources hash.
    source_paths: tuple[Path, ...]


def settings_hash(zooms: ElevationZooms) -> str:
    """
    Why this exists:
        Rebuild a pack when its recipe changes.
    When to use:
        When writing a manifest.
    What to expect:
        64 hex characters over the layout, the zooms, the water rule and the fill rule.
    """

    payload = {
        "schema": SCHEMA_VERSION,
        "layout": "delta16-low-high-mask",
        "zooms": [zooms.strategic, zooms.battle],
        "waterShare": WATER_SHARE,
        "supersample": DEFAULT_SETTINGS.water_supersample,
        "polarFill": [17520, 19220, 1200],
        "coarseSourceMaxZoom": COARSE_SOURCE_MAX_ZOOM,
    }
    return hashlib.sha256(json.dumps(payload, sort_keys=True, separators=(",", ":")).encode("utf-8")).hexdigest()


def tile_name(zoom: int, column: int, row: int) -> str:
    """
    Why this exists:
        Name a tile the same way in the manifest and in the zips.
    When to use:
        Wherever a tile is listed.
    What to expect:
        ``z/x/y``.
    """

    return f"{zoom}/{column}/{row}"


def write_pack_files(
    output_dir: Path,
    map_id: str,
    zooms: ElevationZooms,
    stored: dict[str, bytes],
    ocean: Sequence[str],
    hashes: tuple[str, str],
) -> dict[str, int]:
    """
    Why this exists:
        Turn encoded tiles into partition zips and a manifest, with no raster work.
    When to use:
        At the end of ``write_elevation_pack``, and in tests.
    What to expect:
        ``stored`` maps ``z/x/y`` to an encoded tile. Each partition zip holds ``z/x/y.bin`` members,
        and the manifest zip holds the sorted manifest. Returns the compressed bytes of the tiles for each zoom.
        Writing the same input twice gives the same bytes.
    Exceptions:
        ``ValueError`` when a partition zip is larger than 95 MB.
    """

    partitions: dict[str, dict[str, bytes]] = {}
    for name, payload in stored.items():
        zoom, column, row = (int(part) for part in name.split("/"))
        partitions.setdefault(ancestor_key(zoom, column, row), {})[f"{name}.bin"] = payload
    digests: dict[str, str] = {}
    bytes_by_zoom: dict[int, int] = {zooms.strategic: 0, zooms.battle: 0}
    for key in sorted(partitions):
        path = output_dir / f"{key}.zip"
        digests[key] = write_stored_zip(path, partitions[key], deflate=True)
        size = path.stat().st_size
        if size > MAX_PARTITION_BYTES:
            raise ValueError(f"{path.name} is {size} bytes, above the 95 MB limit")
        with zipfile.ZipFile(path) as archive:
            for info in archive.infolist():
                zoom = int(info.filename.split("/")[0])
                bytes_by_zoom[zoom] = bytes_by_zoom.get(zoom, 0) + info.compress_size
    manifest = {
        "schema_version": SCHEMA_VERSION,
        "map_id": map_id,
        "strategic_zoom": zooms.strategic,
        "battle_zoom": zooms.battle,
        "settings_hash": hashes[0],
        "sources_hash": hashes[1],
        "partitions": digests,
        "tiles": _sorted_names(stored),
        "ocean_tiles": _sorted_names(ocean),
    }
    encoded = json.dumps(manifest, sort_keys=True, indent=2).encode("utf-8")
    write_stored_zip(output_dir / f"{MANIFEST_NAME}.zip", {MANIFEST_NAME: encoded}, deflate=True)
    return bytes_by_zoom


def write_elevation_pack(request: ElevationPackRequest) -> dict[str, int]:
    """
    Why this exists:
        Build every tile one map needs, in one process, because a second process holds a second ocean.
    When to use:
        As the ``pack`` command.
    What to expect:
        Blocks of 4 by 4 tiles are read, thresholded for water, encoded and collected. A line is printed for
        each block row. Returns the approximate zip bytes for each zoom, keyed by zoom number as text.
    Exceptions:
        ``ValueError`` when a partition is above 95 MB.
    """

    zooms = request.zooms
    wanted = {
        zooms.strategic: strategic_tiles(request.cells, zooms.strategic),
        zooms.battle: battle_tiles(request.cells, zooms.battle),
    }
    clip = LonLatBox(-180.0, -MAX_MERCATOR_LAT_DEG, 180.0, MAX_MERCATOR_LAT_DEG)
    ocean, lakes = load_water_layers_3857(request.data_root, clip, request.work_dir)
    stored: dict[str, bytes] = {}
    ocean_tiles: list[str] = []
    with rasterio.open(request.world_dem) as coarse, rasterio.open(request.fine_dem) as fine:
        for zoom in sorted(wanted):
            _render_zoom(zoom, wanted[zoom], (coarse, fine), (ocean, lakes), (stored, ocean_tiles))
    hashes = (settings_hash(zooms), sources_hash(list(request.source_paths)))
    request.output_dir.mkdir(parents=True, exist_ok=True)
    totals = write_pack_files(request.output_dir, request.map_id, zooms, stored, ocean_tiles, hashes)
    for zoom in sorted(totals):
        print(f"zoom {zoom}: {totals[zoom]} bytes", flush=True)
    return {str(zoom): size for zoom, size in totals.items()}


def render_block_arrays(
    dem_dataset: rasterio.DatasetReader,
    block: TileBlock,
    layers: tuple,
    resampling: Resampling = Resampling.average,
) -> tuple[np.ndarray, np.ndarray, np.ndarray]:
    """
    Why this exists:
        Read one block's heights and water in the form the tiles store.
    When to use:
        From ``_render_zoom``.
    What to expect:
        Whole-meter heights (sea at 0, lakes at their source height), the water mask for sea and lakes,
        and the sea mask. All are block-sized arrays.
    """

    shape = (block.height_px(), block.width_px())
    bounds = block.bounds_3857()
    supersample = DEFAULT_SETTINGS.water_supersample
    sea = water_coverage(layers[0], bounds, shape, supersample) >= WATER_SHARE
    lake = water_coverage(layers[1], bounds, shape, supersample) >= WATER_SHARE
    if sea.all():
        return np.zeros(shape, dtype=np.int16), sea, sea
    heights = np.rint(read_dem_3857(dem_dataset, bounds, shape, resampling))
    heights = np.clip(heights, MIN_HEIGHT, MAX_HEIGHT).astype(np.int16)
    heights[sea] = 0
    return heights, sea | lake, sea


def _render_zoom(zoom: int, needed: set[tuple[int, int]], datasets: tuple, layers: tuple, outputs: tuple) -> None:
    """
    Why this exists:
        Render every block of one zoom that holds a wanted tile.
    When to use:
        From ``write_elevation_pack``, once for each zoom.
    What to expect:
        Encoded tiles are added to ``outputs[0]`` and all-sea tiles to ``outputs[1]``.
    """

    stored, ocean_tiles = outputs
    blocks = sorted({(column // BLOCK_TILES, row // BLOCK_TILES) for column, row in needed}, key=lambda item: (item[1], item[0]))
    last_row = None
    for block_column, block_row in blocks:
        if block_row != last_row:
            print(f"zoom {zoom} block row {block_row} of {2**zoom // BLOCK_TILES}", flush=True)
            last_row = block_row
        block = TileBlock(zoom, block_column * BLOCK_TILES, block_column * BLOCK_TILES + BLOCK_TILES - 1, block_row * BLOCK_TILES, block_row * BLOCK_TILES + BLOCK_TILES - 1)
        south = latitude_of_y(block.bounds_3857()[1])
        use_coarse = zoom <= COARSE_SOURCE_MAX_ZOOM or south < FILL_LATITUDE
        dataset = datasets[0] if use_coarse else datasets[1]
        heights, water, sea = render_block_arrays(dataset, block, layers)
        for column in range(block.x_min, block.x_max + 1):
            for row in range(block.y_min, block.y_max + 1):
                if (column, row) not in needed:
                    continue
                x0 = (column - block.x_min) * 256
                y0 = (row - block.y_min) * 256
                window = (slice(y0, y0 + 256), slice(x0, x0 + 256))
                name = tile_name(zoom, column, row)
                if sea[window].all():
                    ocean_tiles.append(name)
                else:
                    stored[name] = encode_tile(heights[window], water[window])
    LOGGER.log(TRACE_LEVEL, "render_zoom zoom=%s stored=%s.", zoom, len(stored))


def _sorted_names(names: Sequence[str]) -> list[str]:
    """
    Why this exists:
        List tiles in numeric order so that a manifest is stable.
    When to use:
        When writing the manifest.
    What to expect:
        The ``z/x/y`` names sorted by zoom, column and row.
    """

    return sorted(names, key=lambda name: tuple(int(part) for part in name.split("/")))
