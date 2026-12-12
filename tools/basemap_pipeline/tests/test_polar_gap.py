"""Contracts for the Antarctica gap fill."""

from __future__ import annotations

import unittest

import numpy as np

from tools.basemap_pipeline.dem_source import GMTED_NODATA
from tools.basemap_pipeline.polar_gap import fill_gap_values


class FillGapTests(unittest.TestCase):
    """The array fill, with no files."""

    def make_values(self) -> tuple[np.ndarray, np.ndarray]:
        """Makes a ramp of known land on the right and a gap of no data on the left."""
        values = np.full((20, 40), GMTED_NODATA, dtype=np.int16)
        values[:, 25:] = 2000
        sea = np.zeros(values.shape, dtype=bool)
        sea[:, :8] = True
        return values, sea

    def test_sea_becomes_zero_land_is_filled_and_known_pixels_stay(self) -> None:
        """Sea without data is 0, land without data is interpolated, and data is untouched."""
        values, sea = self.make_values()
        result = fill_gap_values(values, sea)
        self.assertTrue((result[:, :8] == 0).all())
        self.assertTrue((result[:, 8:25] != GMTED_NODATA).all())
        self.assertTrue((result[:, 8:25] >= 0).all() and (result[:, 8:25] <= 2000).all())
        self.assertTrue(np.array_equal(result[:, 25:], values[:, 25:]))

    def test_fill_gives_no_cliff_at_the_edge_of_the_known_ground(self) -> None:
        """The step across the old edge is small after the fill."""
        values, sea = self.make_values()
        result = fill_gap_values(values, sea)
        self.assertLess(abs(int(result[5, 25]) - int(result[5, 24])), 300)


if __name__ == "__main__":
    unittest.main()
