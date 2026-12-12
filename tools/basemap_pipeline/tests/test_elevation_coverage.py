"""Contracts for the tiles that an elevation pack covers."""

from __future__ import annotations

import math
import tempfile
import unittest
from pathlib import Path

import h3

from tools.basemap_pipeline import elevation_cli
from tools.basemap_pipeline.battle_footprint import battle_footprint
from tools.basemap_pipeline.elevation_coverage import (
    all_tiles,
    battle_tiles,
    strategic_tiles,
    tiles_for_box,
    zooms_for,
)
from tools.basemap_pipeline.web_mercator import lonlat_to_tile
from tools.regional_pipeline.region_catalog import region_by_id


def region_cells(region_id: str) -> list[str]:
    """Reads a region's strategic cells from its committed manifest."""
    with tempfile.TemporaryDirectory() as folder:
        return list(elevation_cli.region_cells(region_id, Path(folder)))


def tile_of(lat: float, lng: float, center_lng: float, zoom: int) -> tuple[int, int]:
    """Finds the tile of a point whose longitude is wrapped, as a client would."""
    aligned = lng
    while aligned - center_lng > 180:
        aligned -= 360
    while center_lng - aligned > 180:
        aligned += 360
    column = math.floor((aligned + 180.0) / 360.0 * 2**zoom) % 2**zoom
    return column, lonlat_to_tile(0.0, lat, zoom)[1]


class ZoomTests(unittest.TestCase):
    """The zoom table."""

    def test_table(self) -> None:
        """Each strategic resolution has its two zooms."""
        self.assertEqual((5, 6), (zooms_for(1).strategic, zooms_for(1).battle))
        self.assertEqual((5, 7), (zooms_for(2).strategic, zooms_for(2).battle))
        self.assertEqual((6, 8), (zooms_for(3).strategic, zooms_for(3).battle))
        with self.assertRaises(ValueError):
            zooms_for(4)

    def test_global_takes_every_tile(self) -> None:
        """No cell list means the whole world at both zooms."""
        self.assertEqual(all_tiles(5), strategic_tiles(None, 5))
        self.assertEqual(4**6, len(battle_tiles(None, 6)))

    def test_box_wraps_columns_across_180(self) -> None:
        """A box from 170 to 190 degrees takes columns on both edges of the world."""
        columns = {column for column, _ in tiles_for_box(170, -10, 190, 10, 6)}
        self.assertIn(0, columns)
        self.assertIn(63, columns)
        self.assertEqual(64, len({column for column, _ in tiles_for_box(-180, -10, 180, 10, 6)}))


class WesternEuropeTests(unittest.TestCase):
    """Battle tiles cover every cell of every battle."""

    def test_every_tactical_boundary_point_has_a_battle_tile(self) -> None:
        """The pack's battle tiles hold each boundary point of each cell in each strategic hex's footprint."""
        cells = region_cells("western_europe")
        definition = region_by_id("western_europe")
        zoom = zooms_for(definition.strategic_resolution).battle
        tiles = battle_tiles(cells, zoom)
        on_map = set(cells)
        missing = 0
        for strategic in cells:
            center_lng = h3.cell_to_latlng(strategic)[1]
            for tactical in battle_footprint(strategic, on_map, definition.tactical_resolution).cells:
                for lat, lng in h3.cell_to_boundary(tactical):
                    if tile_of(lat, lng, center_lng, zoom) not in tiles:
                        missing += 1
        self.assertEqual(0, missing)


class AntimeridianAndPoleTests(unittest.TestCase):
    """Maps that cross 180 degrees and hold a pole."""

    def test_australia_new_zealand_covers_both_sides_of_180(self) -> None:
        """Strategic tiles include columns at both ends of the world."""
        cells = region_cells("australia_new_zealand")
        zoom = zooms_for(region_by_id("australia_new_zealand").strategic_resolution).strategic
        columns = {column for column, _ in strategic_tiles(cells, zoom)}
        self.assertIn(0, columns)
        self.assertIn(2**zoom - 1, columns)
        for cell in cells:
            lat, lng = h3.cell_to_latlng(cell)
            self.assertIn(tile_of(lat, lng, lng, zoom), strategic_tiles(cells, zoom))

    def test_polar_cells_of_eastern_europe_take_every_column(self) -> None:
        """A cell that holds a pole covers every column of its rows."""
        cells = region_cells("eastern_europe")
        zoom = zooms_for(region_by_id("eastern_europe").strategic_resolution).battle
        polar = [cell for cell in cells if abs(h3.cell_to_latlng(cell)[0]) > 85.0]
        self.assertTrue(polar)
        tiles = battle_tiles(polar, zoom)
        self.assertEqual(2**zoom, len({column for column, _ in tiles}))
        self.assertTrue(all(tile_of(lat, lng, h3.cell_to_latlng(cell)[1], zoom) in tiles for cell in cells for lat, lng in h3.cell_to_boundary(cell) if cell in polar))


if __name__ == "__main__":
    unittest.main()
