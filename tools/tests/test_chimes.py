"""Tests of the chime builder."""
import struct
import unittest

from tools.chimes import build


class ChimeTests(unittest.TestCase):
    """A fresh build matches the committed files, and the sounds are audible and unclipped."""

    def test_fresh_build_matches_committed_files(self):
        for name, frames in build.build().items():
            self.assertTrue(build.same_within_one_step(frames, build.read_frames(build.OUTPUT / name)), name)

    def test_check_exits_with_zero(self):
        self.assertEqual(0, build.main(["--check"]))

    def test_sounds_are_not_silent_and_not_clipped(self):
        for name, frames in build.build().items():
            samples = struct.unpack(f"<{len(frames) // 2}h", frames)
            peak = max(abs(value) for value in samples)
            self.assertGreater(peak, 3000, name)
            self.assertLess(peak, 32767, name)

    def test_double_chime_is_longer(self):
        built = build.build()
        self.assertGreater(len(built["match_over.wav"]), len(built["ready.wav"]))

    def test_a_difference_of_two_steps_is_refused(self):
        left = struct.pack("<2h", 10, 10)
        self.assertTrue(build.same_within_one_step(left, struct.pack("<2h", 11, 9)))
        self.assertFalse(build.same_within_one_step(left, struct.pack("<2h", 12, 10)))


if __name__ == "__main__":
    unittest.main()
