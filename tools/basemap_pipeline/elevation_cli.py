"""Build the elevation packs.

Run ``python -m tools.basemap_pipeline.elevation_cli {sources|pack}``. ``sources`` writes the 30-arc-second
world raster and its filled copy, and needs the mosaics that ``basemap_cli sources`` writes.
``pack --map ID`` writes the tiles of one map, where ``global`` is the whole world.
"""

from __future__ import annotations

import argparse
import json
import logging
import sys
from pathlib import Path

from tools.basemap_pipeline.basemap_settings import DEFAULT_GMTED_DIR
from tools.basemap_pipeline.elevation_coverage import zooms_for
from tools.basemap_pipeline.elevation_pack import ElevationPackRequest, write_elevation_pack
from tools.basemap_pipeline.polar_gap import fill_polar_gap
from tools.basemap_pipeline.region_inputs import read_region_json
from tools.basemap_pipeline.world_dem import build_world_dem, sample_elevation
from tools.regional_pipeline.region_catalog import region_by_id
from tools.regional_pipeline.region_manifest import read_manifest
from tools.regional_pipeline.region_paths import REGIONS_ROOT
from tools.terrain_pipeline.config import InputRasterSet

LOGGER = logging.getLogger(__name__)

# Names of the files that ``sources`` leaves in the work folder.
WORLD_DEM_NAME = "dem_30s.tif"
FILLED_DEM_NAME = "dem_30s_filled.tif"


def run_sources(data_root: Path, work_dir: Path) -> int:
    """
    Why this exists:
        Write the two rasters that the elevation tiles read at the coarse zooms.
    When to use:
        As the ``sources`` command, after ``basemap_cli sources``.
    What to expect:
        ``dem_30s.tif`` when it is missing, then ``dem_30s_filled.tif``. Returns 0.
    Exceptions:
        ``ValueError`` when the mosaics are missing.
    """

    fine_vrt = work_dir / "bln075.vrt"
    coarse_vrt = work_dir / "dsc300.vrt"
    if not fine_vrt.is_file() or not coarse_vrt.is_file():
        raise ValueError("run basemap_cli sources first")
    world = work_dir / WORLD_DEM_NAME
    if not world.is_file():
        build_world_dem(fine_vrt, coarse_vrt, world)
    filled = fill_polar_gap(world, data_root / InputRasterSet().ocean_shapefile_name, work_dir / FILLED_DEM_NAME)
    print(f"mont blanc 30s {sample_elevation(filled, 6.865, 45.833)}")
    return 0


def region_cells(region_id: str, work_dir: Path) -> tuple[str, ...]:
    """
    Why this exists:
        Read a region's strategic cells from its committed manifest.
    When to use:
        Before choosing the tiles of a regional pack.
    What to expect:
        The cell indexes in manifest order.
    Exceptions:
        ``FileNotFoundError`` when the manifest zip is missing.
    """

    document = read_region_json(region_id, "region_manifest.json", REGIONS_ROOT)
    path = work_dir / f"{region_id}_region_manifest.json"
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(document), encoding="utf-8")
    return tuple(read_manifest(path).footprint.roles)


def run_pack(map_id: str, gmted_dir: Path, data_root: Path, work_dir: Path, output_dir: Path) -> int:
    """
    Why this exists:
        Write one map's elevation pack.
    When to use:
        As the ``pack`` command, after ``sources``.
    What to expect:
        The zips in ``output_dir`` and a line of bytes for each zoom. Returns 0.
    Exceptions:
        ``ValueError`` when ``sources`` has not run or the map is unknown.
    """

    world = work_dir / FILLED_DEM_NAME
    fine = work_dir / "bln075.vrt"
    if not world.is_file() or not fine.is_file():
        raise ValueError("run the sources commands first")
    if map_id == "global":
        cells, resolution = None, 1
    else:
        cells, resolution = region_cells(map_id, work_dir), region_by_id(map_id).strategic_resolution
    ocean_names = (InputRasterSet().ocean_shapefile_name, InputRasterSet().lake_shapefile_name)
    sources = sorted(gmted_dir.glob("*075.tif")) + sorted(gmted_dir.glob("*300.tif")) + [data_root / name for name in ocean_names]
    write_elevation_pack(
        ElevationPackRequest(map_id, cells, zooms_for(resolution), world, fine, data_root, work_dir, output_dir, tuple(sources))
    )
    return 0


def _parser() -> argparse.ArgumentParser:
    """
    Why this exists:
        Share the path options between the two commands.
    When to use:
        From ``main``.
    What to expect:
        A parser with ``sources`` and ``pack``.
    """

    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    for name in ("sources", "pack"):
        command = commands.add_parser(name)
        command.add_argument("--gmted-dir", type=Path, default=DEFAULT_GMTED_DIR)
        command.add_argument("--data-root", type=Path, default=InputRasterSet().root)
        command.add_argument("--work", type=Path, default=Path(".test/basemap/world/work"))
        command.add_argument("--verbose", action="store_true")
        if name == "pack":
            command.add_argument("--map", required=True, dest="map_id")
            command.add_argument("--output", type=Path, required=True)
    return parser


def main(argv: list[str] | None = None) -> int:
    """
    Why this exists:
        Run one command and turn a failure into an exit code.
    When to use:
        From ``python -m tools.basemap_pipeline.elevation_cli``.
    What to expect:
        0 on success, 1 with a printed message on a failure.
    """

    args = _parser().parse_args(argv)
    logging.basicConfig(level=logging.DEBUG if args.verbose else logging.INFO, format="%(levelname)s %(message)s")
    try:
        if args.command == "sources":
            return run_sources(args.data_root, args.work)
        return run_pack(args.map_id, args.gmted_dir, args.data_root, args.work, args.output)
    except (ValueError, FileNotFoundError, KeyError) as error:
        print(f"elevation build failed: {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
