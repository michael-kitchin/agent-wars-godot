"""Fill the land between 56 and 70 degrees south, where the GMTED2010 files hold no heights."""

from __future__ import annotations

import logging
import shutil
from pathlib import Path
from typing import Final

import numpy as np
import rasterio
from rasterio.enums import Resampling
from rasterio.features import rasterize
from rasterio.fill import fillnodata
from rasterio.windows import Window

from tools.basemap_pipeline.dem_source import GMTED_NODATA
from tools.basemap_pipeline.proj_runtime import use_current_proj_data

use_current_proj_data()

from tools.terrain_pipeline.logging_utils import TRACE_LEVEL
from tools.terrain_pipeline.ocean_mask import load_ocean_union_wgs84

LOGGER = logging.getLogger(__name__)

# First and last-plus-one rows of the 30-arc-second world raster that hold the gap: 56 degrees south to just below 70.
GAP_FIRST_ROW: Final = 17520
GAP_END_ROW: Final = 19220
# How far, in pixels, a land pixel may be from known ground and still be filled.
FILL_SEARCH_PIXELS: Final = 1200
# Overview factors, the same as ``build_world_dem``.
OVERVIEW_FACTORS: Final = [2, 4, 8, 16, 32, 64]


def fill_gap_values(values: np.ndarray, sea: np.ndarray, nodata: int = GMTED_NODATA) -> np.ndarray:
    """
    Why this exists:
        Keep the fill itself free of files, so that a test can run it on a small array.
    When to use:
        From ``fill_polar_gap`` and from tests.
    What to expect:
        A copy of ``values`` in which sea pixels without data are 0 and the remaining pixels without
        data are interpolated from their neighbors, up to 1,200 pixels away. Known pixels do not change.
        A pixel that is too far from any known one stays at ``nodata``.
    """

    result = values.copy()
    missing = result == nodata
    result[missing & sea] = 0
    known = (result != nodata).astype(np.uint8)
    filled = fillnodata(
        result.astype(np.float32),
        mask=known,
        max_search_distance=FILL_SEARCH_PIXELS,
        smoothing_iterations=0,
    )
    target = result == nodata
    result[target] = np.rint(filled[target]).astype(result.dtype)
    return result


def fill_polar_gap(world_dem: Path, ocean_shapefile: Path, destination: Path) -> Path:
    """
    Why this exists:
        Stop the land of Antarctica between 56 and 70 degrees south from reading as sea level.
        Without a fill there is a cliff of about 2,000 meters at 70 degrees south.
    When to use:
        After ``build_world_dem``, as the second step of the elevation ``sources`` command.
    What to expect:
        ``destination`` is a copy of ``world_dem`` whose rows 17,520 to 19,219 have no gaps, with
        overviews rebuilt last. The hillshade keeps reading the original file.
    """

    LOGGER.debug("fill_polar_gap dem=%s dest=%s.", world_dem, destination)
    destination.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(world_dem, destination)
    with rasterio.open(destination, "r+") as dataset:
        window = Window(0, GAP_FIRST_ROW, dataset.width, GAP_END_ROW - GAP_FIRST_ROW)
        values = dataset.read(1, window=window)
        transform = dataset.window_transform(window)
        ocean = load_ocean_union_wgs84(ocean_shapefile)
        sea = rasterize([(ocean, 1)], out_shape=values.shape, transform=transform, fill=0, dtype="uint8").astype(bool)
        filled = fill_gap_values(values, sea, int(dataset.nodata))
        changed = values != filled
        print(f"polar gap: {int(changed.sum())} of {values.size} pixels filled", flush=True)
        output = np.where(changed, filled, values).astype(values.dtype)
        dataset.write(output, 1, window=window)
    with rasterio.open(destination, "r+") as dataset:
        dataset.build_overviews(OVERVIEW_FACTORS, Resampling.average)
    LOGGER.log(TRACE_LEVEL, "fill_polar_gap done.")
    return destination
