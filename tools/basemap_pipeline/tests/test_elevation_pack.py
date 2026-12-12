"""Contracts for writing an elevation pack, with no source data."""

from __future__ import annotations

import json
import tempfile
import unittest
import zipfile
from pathlib import Path

import numpy as np

from tools.basemap_pipeline.elevation_coverage import ElevationZooms
from tools.basemap_pipeline.elevation_pack import MANIFEST_NAME, write_pack_files
from tools.basemap_pipeline.elevation_tiles import decode_tile, encode_tile
from tools.basemap_pipeline.pack_writer import write_stored_zip

ZOOMS = ElevationZooms(6, 8)


def two_tiles() -> dict[str, bytes]:
    """Makes two small known tiles, one on each zoom."""
    heights = np.arange(65536, dtype=np.int64).reshape(256, 256) % 3000 - 100
    water = np.zeros((256, 256), dtype=bool)
    water[:10] = True
    return {"6/31/20": encode_tile(heights.astype(np.int16), water), "8/125/80": encode_tile(heights.astype(np.int16) // 2, water)}


class PackFileTests(unittest.TestCase):
    """The manifest and the zips."""

    def write(self, folder: Path) -> dict[str, int]:
        """Writes the two-tile pack into a folder."""
        return write_pack_files(folder, "western_europe", ZOOMS, two_tiles(), ["6/30/20"], ("a" * 64, "b" * 64))

    def test_manifest_lists_tiles_partitions_and_ocean(self) -> None:
        """The manifest has the documented keys and a digest for each partition."""
        with tempfile.TemporaryDirectory() as name:
            folder = Path(name)
            self.write(folder)
            with zipfile.ZipFile(folder / f"{MANIFEST_NAME}.zip") as archive:
                manifest = json.loads(archive.read(MANIFEST_NAME))
            self.assertEqual("1.0.0", manifest["schema_version"])
            self.assertEqual(["6/31/20", "8/125/80"], manifest["tiles"])
            self.assertEqual(["6/30/20"], manifest["ocean_tiles"])
            self.assertEqual({"z3_x3_y2", "z5_x15_y10"}, set(manifest["partitions"]))
            with zipfile.ZipFile(folder / "z3_x3_y2.zip") as archive:
                heights, water = decode_tile(archive.read("6/31/20.bin"))
            self.assertEqual(-100, heights[0, 0])
            self.assertTrue(water[9, 0] and not water[10, 0])

    def test_writing_twice_gives_the_same_bytes(self) -> None:
        """A second write of the same input is byte for byte equal."""
        with tempfile.TemporaryDirectory() as first, tempfile.TemporaryDirectory() as second:
            self.write(Path(first))
            self.write(Path(second))
            for path in sorted(Path(first).iterdir()):
                self.assertEqual(path.read_bytes(), (Path(second) / path.name).read_bytes())

    def test_stored_zip_without_deflate_still_stores(self) -> None:
        """The default of write_stored_zip keeps members stored and deflate compresses them."""
        with tempfile.TemporaryDirectory() as name:
            plain, packed = Path(name) / "a.zip", Path(name) / "b.zip"
            write_stored_zip(plain, {"x": b"a" * 1000})
            write_stored_zip(packed, {"x": b"a" * 1000}, deflate=True)
            with zipfile.ZipFile(plain) as archive:
                self.assertEqual(zipfile.ZIP_STORED, archive.getinfo("x").compress_type)
            with zipfile.ZipFile(packed) as archive:
                self.assertEqual(zipfile.ZIP_DEFLATED, archive.getinfo("x").compress_type)
                self.assertLess(archive.getinfo("x").compress_size, 100)


if __name__ == "__main__":
    unittest.main()
