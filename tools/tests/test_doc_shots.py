"""Tests of the picture driver. They need no Godot, no window and no transcripts."""

from __future__ import annotations

import json
import tempfile
import unittest
from pathlib import Path

from PIL import Image

from tools.doc_shots.__main__ import check_scratch
from tools.doc_shots.cropping import make_picture, read_sidecar
from tools.doc_shots.godot_run import find_errors, matches_option, redact
from tools.doc_shots.manifest import MANIFEST, Shot, ShotError, load_manifest


def shot(kind: str = "crop", size: tuple[int, int] = (10, 5), padding: int = 0) -> Shot:
    """A made-up shot."""
    return Shot("x.png", size, kind, "title-screen", (), (), padding, (40, 30))


class ManifestTests(unittest.TestCase):
    """The manifest file."""

    def test_the_committed_manifest_is_valid_and_its_names_are_unique(self) -> None:
        shots = load_manifest()
        self.assertGreater(len(shots), 0)
        self.assertEqual(len({s.file for s in shots}), len(shots))

    def write(self, entries: list[dict]) -> Path:
        folder = Path(tempfile.mkdtemp())
        self.addCleanup(lambda: [p.unlink() for p in folder.iterdir()] and folder.rmdir())
        path = folder / "shots.json"
        path.write_text(json.dumps(entries), encoding="utf-8")
        return path

    def entry(self, **changes) -> dict:
        base = {"file": "a.png", "size": [10, 10], "kind": "full", "docshot": "title-screen"}
        return {**base, **changes}

    def test_a_repeated_file_a_bad_kind_a_bad_size_and_an_unknown_input_are_refused(self) -> None:
        for entries, text in (
            ([self.entry(), self.entry()], "twice"),
            ([self.entry(kind="video")], "kind"),
            ([self.entry(size=[0, 10])], "size"),
            ([self.entry(inputs=["nothing"])], "input"),
            ([self.entry(file="a.jpg")], "PNG"),
            ([self.entry(window=[20, 20])], "window"),
            ([self.entry(docshot="", kind="crop", window=[20, 20])], "map proof"),
            ([self.entry(docshot="", inputs=["observed-match"])], "map proof"),
        ):
            with self.assertRaises(ShotError) as caught:
                load_manifest(self.write(entries))
            self.assertIn(text, str(caught.exception))

    def test_the_manifest_path_is_next_to_the_package(self) -> None:
        self.assertEqual(MANIFEST.name, "shots.json")


class CropTests(unittest.TestCase):
    """Crop math on a synthetic image."""

    def window(self) -> Image.Image:
        image = Image.new("RGB", (40, 30), (0, 0, 0))
        image.paste((255, 0, 0), (5, 6, 15, 11))
        return image

    def test_a_crop_cuts_the_rectangle_and_keeps_its_own_size(self) -> None:
        picture = make_picture(self.window(), (5, 6, 10, 5), shot())
        self.assertEqual(picture.size, (10, 5))
        self.assertEqual(picture.getpixel((0, 0)), (255, 0, 0))

    def test_padding_grows_the_rectangle_but_stops_at_the_window(self) -> None:
        self.assertEqual(make_picture(self.window(), (5, 6, 10, 5), shot(padding=3)).size, (16, 11))
        self.assertEqual(make_picture(self.window(), (0, 0, 10, 5), shot(padding=3)).size, (13, 8))

    def test_an_empty_or_outside_rectangle_is_refused(self) -> None:
        for rectangle in ((5, 6, 0, 5), (35, 6, 10, 5), (-1, 0, 4, 4), (0, 28, 4, 4)):
            with self.assertRaises(ShotError):
                make_picture(self.window(), rectangle, shot())

    def test_a_full_shot_must_have_the_exact_size_and_no_rectangle(self) -> None:
        full = Shot("f.png", (40, 30), "full", "title-screen", (), (), 0, (40, 30))
        self.assertEqual(make_picture(self.window(), None, full).size, (40, 30))
        wrong = Shot("f.png", (41, 30), "full", "title-screen", (), (), 0, (41, 30))
        with self.assertRaises(ShotError):
            make_picture(self.window(), None, wrong)
        with self.assertRaises(ShotError):
            make_picture(self.window(), (0, 0, 4, 4), full)

    def test_the_sidecar_is_read_with_a_null_crop_and_a_damaged_file_is_refused(self) -> None:
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "a.json"
            path.write_text('{"crop": null, "window": [40, 30]}', encoding="utf-8")
            self.assertEqual(read_sidecar(path, shot()), (None, (40, 30)))
            path.write_text('{"crop": [1, 2, 3, 4], "window": [40, 30]}', encoding="utf-8")
            self.assertEqual(read_sidecar(path, shot())[0], (1, 2, 3, 4))
            path.write_text("{", encoding="utf-8")
            with self.assertRaises(ShotError) as caught:
                read_sidecar(path, shot())
            self.assertNotIn(folder, str(caught.exception))


class RunTests(unittest.TestCase):
    """Reading Godot's output and the scratch folder rule."""

    def test_error_lines_are_found_and_engine_warnings_are_not(self) -> None:
        output = "WARNING: something\n12:00 info\nERROR: broke\n  SCRIPT ERROR: bad\nUSER ERROR: no\n"
        self.assertEqual(find_errors(output), ["ERROR: broke", "SCRIPT ERROR: bad", "USER ERROR: no"])

    def test_redact_hides_the_given_folders(self) -> None:
        folder = Path(tempfile.gettempdir()) / "secret-scratch"
        text = redact(f"ERROR: cannot read {folder}/a.png and {folder.as_posix()}/b", [folder])
        self.assertNotIn("secret-scratch", text)

    def test_a_scratch_folder_inside_the_repository_is_refused(self) -> None:
        from tools.repo_paths import REPOSITORY_ROOT

        with self.assertRaises(ShotError):
            check_scratch(REPOSITORY_ROOT / "doc" / "scratch-never")
        with self.assertRaises(ShotError):
            check_scratch(REPOSITORY_ROOT)
        with tempfile.TemporaryDirectory() as folder:
            self.assertEqual(check_scratch(Path(folder) / "new"), (Path(folder) / "new").resolve())

    def test_a_helper_program_that_cannot_start_is_a_shot_error_without_a_path(self) -> None:
        from tools.doc_shots.inputs import _run

        with self.assertRaises(ShotError) as caught:
            _run(["no-such-program-for-doc-shots"], 5, "an input")
        self.assertIn("could not be made", str(caught.exception))

    def test_a_shot_that_writes_a_match_keeps_it_in_the_scratch_folder(self) -> None:
        folder = Path("scratch") / "matches"
        for options in (["load=a.sqlite"], ["match=western_europe"], ["host=on"]):
            self.assertEqual(matches_option(options, folder), [f"matches={folder}"], options)

    def test_a_shot_that_writes_no_match_gets_no_folder(self) -> None:
        folder = Path("scratch") / "matches"
        for options in ([], ["sides=2"], ["recording=a.agentwars"]):
            self.assertEqual(matches_option(options, folder), [], options)


if __name__ == "__main__":
    unittest.main()
