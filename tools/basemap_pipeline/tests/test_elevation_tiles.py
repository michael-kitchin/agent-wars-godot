"""Contracts for the elevation tile layout that the C# client also reads."""

from __future__ import annotations

import unittest

import numpy as np

from tools.basemap_pipeline.elevation_tiles import MASK_BYTES, PAYLOAD_BYTES, PIXEL_COUNT, decode_tile, encode_tile


def blank() -> tuple[np.ndarray, np.ndarray]:
    """Makes an all-zero height array and an all-land mask."""
    return np.zeros((256, 256), dtype=np.int16), np.zeros((256, 256), dtype=bool)


class TileCodingTests(unittest.TestCase):
    """Encoding and decoding one tile."""

    def test_known_pattern_gives_the_documented_bytes(self) -> None:
        """A few set pixels land in the low bytes, high bytes and mask exactly where the format says."""
        heights, water = blank()
        heights[0, 0], heights[0, 1], heights[1, 0] = 5, -3, 7
        water[0, 0] = water[0, 7] = water[0, 8] = True
        payload = encode_tile(heights, water)
        self.assertEqual(PAYLOAD_BYTES, len(payload))
        low, high, mask = payload[:PIXEL_COUNT], payload[PIXEL_COUNT : 2 * PIXEL_COUNT], payload[2 * PIXEL_COUNT :]
        self.assertEqual([5, 0xF8, 3], list(low[:3]))
        self.assertEqual([0, 0xFF, 0], list(high[:3]))
        self.assertEqual([2, 0xF9], [low[256], low[257]])
        self.assertEqual([0, 0xFF], [high[256], high[257]])
        self.assertEqual((0xF9, 0xFF), (low[512], high[512]))
        self.assertEqual(MASK_BYTES, len(mask))
        self.assertEqual([0x81, 0x80], list(mask[:2]))

    def test_round_trip_keeps_extremes_negatives_and_mask(self) -> None:
        """Heights of -32768 and 32767 side by side wrap and unwrap exactly."""
        generator = np.random.default_rng(7)
        heights = generator.integers(-500, 4000, size=(256, 256)).astype(np.int16)
        heights[10, 10], heights[10, 11], heights[11, 11] = -32768, 32767, -32768
        water = generator.random((256, 256)) > 0.5
        decoded, decoded_water = decode_tile(encode_tile(heights, water))
        self.assertTrue(np.array_equal(heights, decoded))
        self.assertTrue(np.array_equal(water, decoded_water))

    def test_wrong_shapes_and_lengths_are_refused(self) -> None:
        """A bad shape, a bad length and an out-of-range height raise ValueError."""
        heights, water = blank()
        with self.assertRaises(ValueError):
            encode_tile(heights[:10], water)
        with self.assertRaises(ValueError):
            encode_tile(heights.astype(np.int64) + 40000, water)
        with self.assertRaises(ValueError):
            decode_tile(b"\x00" * 10)


if __name__ == "__main__":
    unittest.main()
