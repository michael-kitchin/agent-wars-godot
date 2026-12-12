"""Tests for tools.generated_packs, using temporary folders only."""

from __future__ import annotations

import os
import tempfile
import unittest
import zipfile
from pathlib import Path

from tools import generated_packs as packs


def make_root(test: unittest.TestCase) -> Path:
    """Makes a temporary generated-data folder with one global pack, one regional pack and a checksum list."""
    holder = tempfile.TemporaryDirectory()
    test.addCleanup(holder.cleanup)
    root = Path(holder.name)
    (root / "regions" / "alpha").mkdir(parents=True)
    pairs = [(root, name) for name in packs.GLOBAL_JSON_FILES]
    pairs += [(root / "regions" / "alpha", name) for name in packs.REGIONAL_JSON_FILES]
    for folder, name in pairs:
        (folder / name).write_text('{"a": 1}', encoding="utf-8")
        packs.write_zip(folder / name)
        (folder / name).unlink()
    packs.write_checksums(root)
    return root


class VerifyTests(unittest.TestCase):
    """Tests the checksum comparison."""

    def test_good_files_pass(self) -> None:
        self.assertEqual([], packs.verify(make_root(self)))

    def test_reports_changed_missing_and_unlisted(self) -> None:
        root = make_root(self)
        (root / "terrain_res1_metadata.json.zip").write_bytes(b"damaged")
        (root / "regions" / "alpha" / "region_manifest.json.zip").unlink()
        (root / "extra.webp").write_bytes(b"x")
        kinds = {(p.kind, p.path) for p in packs.verify(root)}
        self.assertEqual(
            {
                ("changed", "terrain_res1_metadata.json.zip"),
                ("missing", "regions/alpha/region_manifest.json.zip"),
                ("unlisted", "extra.webp"),
            },
            kinds,
        )


class UnpackTests(unittest.TestCase):
    """Tests extraction."""

    def test_writes_json(self) -> None:
        root = make_root(self)
        written = packs.unpack(root, regions=["alpha"])
        self.assertEqual(len(packs.REGIONAL_JSON_FILES), len(written))
        self.assertEqual('{"a": 1}', (root / "regions" / "alpha" / "region_manifest.json").read_text(encoding="utf-8"))

    def test_global_unpack_writes_eight_files(self) -> None:
        self.assertEqual(8, len(packs.unpack(make_root(self))))

    def test_unknown_region_fails(self) -> None:
        with self.assertRaises(packs.PackError):
            packs.unpack(make_root(self), regions=["nowhere"])

    def test_refuses_bad_checksum(self) -> None:
        root = make_root(self)
        zip_path = root / "regions" / "alpha" / "region_manifest.json.zip"
        zip_path.write_bytes(zip_path.read_bytes() + b"x")
        with self.assertRaises(packs.PackError):
            packs.unpack(root, regions=["alpha"])

    def test_refuses_wrong_member(self) -> None:
        root = make_root(self)
        zip_path = root / "regions" / "alpha" / "region_manifest.json.zip"
        with zipfile.ZipFile(zip_path, "w") as archive:
            archive.writestr("../evil.json", "{}")
        packs.write_checksums(root)
        with self.assertRaises(packs.PackError):
            packs.unpack(root, regions=["alpha"])
        self.assertFalse((root / "regions" / "evil.json").exists())

    def test_keeps_newer_json(self) -> None:
        root = make_root(self)
        json_path = root / "regions" / "alpha" / "region_manifest.json"
        json_path.write_text("newer", encoding="utf-8")
        future = json_path.with_name(json_path.name + ".zip").stat().st_mtime + 100
        os.utime(json_path, (future, future))
        written = packs.unpack(root, regions=["alpha"])
        self.assertNotIn(json_path, written)
        self.assertEqual("newer", json_path.read_text(encoding="utf-8"))


class ZipTests(unittest.TestCase):
    """Tests zipping."""

    def test_zip_then_verify_passes(self) -> None:
        root = make_root(self)
        json_path = root / "terrain_res1_metadata.json"
        json_path.write_text('{"changed": true}', encoding="utf-8")
        packs.zip_files(["terrain_res1_metadata.json"], root)
        self.assertEqual([], packs.verify(root))
        with zipfile.ZipFile(root / "terrain_res1_metadata.json.zip") as archive:
            self.assertEqual(["terrain_res1_metadata.json"], archive.namelist())

    def test_missing_file_writes_nothing(self) -> None:
        root = make_root(self)
        (root / "terrain_res1_metadata.json").write_text("{}", encoding="utf-8")
        before = (root / "SHA256SUMS").read_text(encoding="utf-8")
        with self.assertRaises(packs.PackError):
            packs.zip_files(["terrain_res1_metadata.json", "terrain_res1_naming.json"], root)
        self.assertEqual(before, (root / "SHA256SUMS").read_text(encoding="utf-8"))
        self.assertEqual([], packs.verify(root))

    def test_region_skips_files_that_do_not_exist(self) -> None:
        root = make_root(self)
        folder = root / "regions" / "alpha"
        (folder / "region_manifest.json").write_text("{}", encoding="utf-8")
        for name in packs.REGIONAL_JSON_FILES[1:]:
            (folder / f"{name}.zip").unlink()
        packs.write_checksums(root)
        zipped = packs.zip_region("alpha", root)
        self.assertEqual([folder / "region_manifest.json.zip"], zipped)
        self.assertEqual([], packs.verify(root))

    def test_region_without_files_fails(self) -> None:
        with self.assertRaises(packs.PackError):
            packs.zip_region("alpha", make_root(self))


if __name__ == "__main__":
    unittest.main()
