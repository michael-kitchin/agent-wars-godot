"""Tests for tools.export_client that never start Godot."""

from __future__ import annotations

import json
import re
import tempfile
import unittest
from pathlib import Path
from unittest import mock

from tools import export_client as export


class CleanableTests(unittest.TestCase):
    """Which folders --clean may delete."""

    def test_folder_below_dist_is_cleanable(self) -> None:
        """A build folder under dist/ may be removed."""
        self.assertTrue(export.is_cleanable(export.DIST_DIR / "windows"))

    def test_dist_itself_and_other_folders_are_not(self) -> None:
        """dist/ itself, the repository and its parent are refused."""
        self.assertFalse(export.is_cleanable(export.DIST_DIR))
        self.assertFalse(export.is_cleanable(export.REPO_ROOT))
        self.assertFalse(export.is_cleanable(export.REPO_ROOT.parent))

    def test_dotdot_escape_is_refused(self) -> None:
        """A path that climbs out of dist/ is resolved before it is judged."""
        self.assertFalse(export.is_cleanable(export.DIST_DIR / ".." / "AgentWars.Godot"))


class ProblemTests(unittest.TestCase):
    """What counts as a failed export."""

    def make_folder(self, with_exe: bool, with_dll: bool) -> Path:
        """Makes an output folder with the chosen files."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        folder = Path(holder.name)
        if with_exe:
            (folder / export.PROGRAM_NAME).write_bytes(b"x")
        if with_dll:
            (folder / "data_AgentWars_windows_x86_64").mkdir()
            (folder / "data_AgentWars_windows_x86_64" / export.ASSEMBLY_NAME).write_bytes(b"x")
        return folder

    def test_good_export_has_no_problems(self) -> None:
        """Program, assembly, exit 0 and clean output pass."""
        self.assertEqual([], export.find_export_problems("done", 0, self.make_folder(True, True)))

    def test_missing_pieces_and_errors_are_reported(self) -> None:
        """Each failure shows as its own reason."""
        problems = export.find_export_problems("ERROR: bad\nno solution file", 1, self.make_folder(False, False))
        self.assertEqual(4, len(problems))

    def test_missing_ready_line_is_not_an_export_problem(self) -> None:
        """The ready line belongs to the start check, not to the export."""
        self.assertEqual([], export.find_export_problems("quiet", 0, self.make_folder(True, True)))


class MapDataTests(unittest.TestCase):
    """Which files an export copies for each map."""

    def make_generated(self, map_ids: list[str]) -> Path:
        """Makes a small data/generated folder that has every pack of the given maps and some others."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        root = Path(holder.name)
        (root / "SHA256SUMS").write_text("sums")
        for name in (*export.GLOBAL_MAP_FILES, export.GLOBAL_ROAD_RAIL_FILE, "terrain_res4_road_rail_cells.json.zip"):
            (root / name).write_text("x")
        for map_id in map_ids:
            if map_id != export.GLOBAL_MAP_ID:
                (root / "regions" / map_id).mkdir(parents=True)
                for name in (*export.REGION_MAP_FILES, export.REGION_ROAD_RAIL_FILE):
                    (root / "regions" / map_id / name).write_text("x")
            (root / "elevation" / map_id).mkdir(parents=True)
            (root / "elevation" / map_id / "elevation_pack.json.zip").write_text("x")
            (root / "elevation" / map_id / "z0_x0_y0.zip").write_text("x")
        (root / "basemap" / "vectors").mkdir(parents=True)
        (root / "basemap" / "land.webp").write_text("x")
        for name in export.SHARED_LINE_FILES:
            (root / name).write_text("x")
        return root

    def test_global_map_files_are_its_packs_and_its_elevation(self) -> None:
        """The global map needs the packs of its list, its road and railway pack, the shared line packs and its elevation folder, and no other pack or basemap picture."""
        root = self.make_generated(["global"])
        names = sorted(path.as_posix() for path in export.map_files("global", root))
        self.assertEqual(
            sorted([*export.GLOBAL_MAP_FILES, export.GLOBAL_ROAD_RAIL_FILE, *export.SHARED_LINE_FILES, "elevation/global/elevation_pack.json.zip", "elevation/global/z0_x0_y0.zip"]),
            names,
        )

    def test_region_needs_its_manifest_and_origin_units_and_no_global_pack(self) -> None:
        """A region copies its own folder's packs and its elevation, and nothing global."""
        root = self.make_generated(["western_europe"])
        names = [path.as_posix() for path in export.map_files("western_europe", root)]
        self.assertIn("regions/western_europe/region_manifest.json.zip", names)
        self.assertIn("regions/western_europe/terrain_res_t_origin_units.json.zip", names)
        self.assertIn("regions/western_europe/terrain_res_t_road_rail_vectors.json.zip", names)
        self.assertEqual(len(export.REGION_MAP_FILES) + 1 + len(export.SHARED_LINE_FILES) + 2, len(names))
        self.assertFalse(any(name.startswith("terrain_res1") for name in names))

    def test_map_without_an_elevation_pack_is_an_error(self) -> None:
        """An ID that has no elevation pack is refused, as is a missing pack."""
        root = self.make_generated(["western_europe"])
        with self.assertRaises(ValueError):
            export.map_files("caribbean", root)
        (root / "regions" / "western_europe" / "region_manifest.json.zip").unlink()
        with self.assertRaises(ValueError):
            export.map_files("western_europe", root)

    def test_copy_puts_the_files_under_data_generated_and_none_copies_nothing(self) -> None:
        """The copy keeps relative paths and brings SHA256SUMS, and an empty list leaves the output alone."""
        root = self.make_generated(["global", "western_europe"])
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        output = Path(holder.name)
        export.copy_map_data([], output, root)
        self.assertEqual([], list(output.iterdir()))
        export.copy_map_data(["global", "western_europe"], output, root)
        target = output / "data" / "generated"
        self.assertTrue((target / "SHA256SUMS").is_file())
        self.assertTrue((target / "terrain_res1_metadata.json.zip").is_file())
        self.assertTrue((target / "elevation" / "western_europe" / "z0_x0_y0.zip").is_file())
        self.assertTrue((target / "basemap" / "vectors" / "admin_borders.json.zip").is_file())
        self.assertTrue((target / "basemap" / "vectors" / "map_labels.json.zip").is_file())
        self.assertFalse((target / "basemap" / "land.webp").exists())

    def test_notices_and_the_font_license_go_next_to_the_program(self) -> None:
        """The license, the notices and the fonts' OFL text are copied by their own names, from the real repository."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        output = Path(holder.name)
        export.copy_notices(output)
        self.assertEqual(
            ["LICENSE", "OFL.txt", "THIRD-PARTY-NOTICES.md", "licenses"], sorted(path.name for path in output.iterdir())
        )
        self.assertIn("SIL OPEN FONT LICENSE", (output / "OFL.txt").read_text(encoding="utf-8"))

    def test_the_host_guide_and_its_sample_settings_go_next_to_the_program(self) -> None:
        """Both files arrive by their download names, from the real repository."""
        output = self.make_folder()
        export.copy_guides(output)
        self.assertEqual(["DEDICATED-HOST.md", "dedicated-host.json"], sorted(path.name for path in output.iterdir()))
        self.assertEqual(
            (export.REPO_ROOT / "doc" / "samples" / "dedicated-host.json").read_bytes(),
            (output / "dedicated-host.json").read_bytes(),
        )

    def test_a_missing_guide_is_an_error(self) -> None:
        """An export without the host's instructions cannot be made."""
        with self.assertRaises(FileNotFoundError):
            export.copy_guides(self.make_folder(), self.make_root())

    def test_licenses_folder_is_copied_with_its_subfolders(self) -> None:
        """A fake root's licenses tree arrives whole under the output."""
        root = self.make_root()
        (root / "licenses" / "godot-1.0").mkdir(parents=True)
        (root / "licenses" / "godot-1.0" / "COPYRIGHT.txt").write_text("x", encoding="utf-8")
        output = self.make_folder()
        export.copy_notices(output, root)
        self.assertTrue((output / "licenses" / "godot-1.0" / "COPYRIGHT.txt").is_file())

    def test_missing_licenses_folder_is_an_error(self) -> None:
        """An export without the vendored notices cannot be made."""
        root = self.make_root()
        with self.assertRaises(FileNotFoundError):
            export.copy_notices(self.make_folder(), root)

    def make_folder(self) -> Path:
        """Makes an empty temporary folder."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        return Path(holder.name)

    def make_root(self) -> Path:
        """Makes a fake repository root that holds only the notice files."""
        root = self.make_folder()
        for relative in export.NOTICE_FILES:
            (root / relative).parent.mkdir(parents=True, exist_ok=True)
            (root / relative).write_text("x", encoding="utf-8")
        return root

    def test_maps_argument_is_parsed(self) -> None:
        """The default lists both maps, none means no map, and duplicates are dropped."""
        self.assertEqual(["global", "western_europe"], export.parse_maps(export.DEFAULT_MAPS))
        self.assertEqual([], export.parse_maps("none"))
        self.assertEqual(["global"], export.parse_maps("global, global"))

    def test_every_pack_that_the_map_loader_reads_is_exported(self) -> None:
        """PackPaths in the C# core names every pack the loader reads, and an exported map cannot load without one of them."""
        source = (export.REPO_ROOT / "AgentWars.Core" / "Maps" / "PackPaths.cs").read_text(encoding="utf-8")
        code = "\n".join(line for line in source.splitlines() if not line.strip().startswith("///"))
        named = re.findall(r'(StrategicPrefix\(mapId\) \+ |TacticalPrefix\(mapId\) \+ )?"([a-z_]+\.json\.zip)"', code)
        self.assertGreater(len(named), 5)
        regional = {("terrain_res_s_" if prefix.startswith("Strategic") else "terrain_res_t_" if prefix else "") + name for prefix, name in named}
        self.assertEqual(regional, set(export.REGION_MAP_FILES))
        only_regional = {"region_manifest.json.zip", "terrain_res_t_origin_units.json.zip"}
        as_global = {name.replace("_res_s_", "_res1_").replace("_res_t_", "_res4_") for name in regional - only_regional}
        self.assertEqual(as_global, set(export.GLOBAL_MAP_FILES))

    def test_real_maps_list_the_packs_that_exist(self) -> None:
        """Both shipped maps resolve against the committed data, so a renamed pack fails here."""
        for map_id in ("global", "western_europe"):
            self.assertGreater(len(export.map_files(map_id)), 5)


class PrepareTests(unittest.TestCase):
    """Refusing a folder that is not empty."""

    def test_empty_or_new_folder_is_accepted(self) -> None:
        """A missing folder is created."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        target = Path(holder.name) / "new"
        self.assertIsNone(export.prepare_output(target, clean=False))
        self.assertTrue(target.is_dir())

    def test_full_folder_is_refused_without_clean(self) -> None:
        """A folder with files stays untouched."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        (Path(holder.name) / "a.txt").write_text("a")
        self.assertIn("not empty", export.prepare_output(Path(holder.name), clean=False) or "")
        self.assertTrue((Path(holder.name) / "a.txt").exists())

    def test_clean_outside_dist_is_refused(self) -> None:
        """--clean never deletes a folder outside dist/."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        (Path(holder.name) / "a.txt").write_text("a")
        self.assertIn("--clean only", export.prepare_output(Path(holder.name), clean=True) or "")
        self.assertTrue((Path(holder.name) / "a.txt").exists())

    def test_clean_removes_the_old_export(self) -> None:
        """--clean leaves an empty folder."""
        with tempfile.TemporaryDirectory() as dist, mock.patch.object(export, "is_cleanable", return_value=True):
            target = Path(dist) / "windows"
            (target / "data").mkdir(parents=True)
            (target / "data" / "a.txt").write_text("a")
            self.assertIsNone(export.prepare_output(target, clean=True))
            self.assertEqual([], list(target.iterdir()))

    def test_clean_keeps_an_export_that_is_in_use(self) -> None:
        """When the program cannot be opened for writing, the reason comes back and every file stays."""
        with tempfile.TemporaryDirectory() as dist, mock.patch.object(export, "is_cleanable", return_value=True):
            target = Path(dist) / "windows"
            target.mkdir()
            (target / "a.txt").write_text("a")
            (target / export.PROGRAM_NAME).write_bytes(b"x")
            with mock.patch.object(Path, "open", side_effect=PermissionError("in use")):
                self.assertIn("still open", export.prepare_output(target, clean=True) or "")
            self.assertTrue((target / "a.txt").exists())




class NoticeProblemTests(unittest.TestCase):
    """Whether the vendored runtime notices match the runtime that an export ships."""

    def make_case(self, frameworks: list[dict[str, str]] | None, folders: list[str]) -> tuple[Path, Path]:
        """Makes an export folder with a runtime configuration (or none) and a root whose licenses hold ``folders``."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        base = Path(holder.name)
        output, root = base / "out", base / "root"
        (output / "data_AgentWars.Godot_windows_x86_64").mkdir(parents=True)
        if frameworks is not None:
            config = {"runtimeOptions": {"includedFrameworks": frameworks}}
            (output / "data_AgentWars.Godot_windows_x86_64" / export.CLIENT_RUNTIME_CONFIG_NAME).write_text(
                json.dumps(config), encoding="utf-8"
            )
            (output / "data_AgentWars.Godot_windows_x86_64" / "AgentWars.Host.runtimeconfig.json").write_text(
                "{}", encoding="utf-8"
            )
        for name in folders:
            (root / "licenses" / name).mkdir(parents=True)
        (root / "licenses").mkdir(parents=True, exist_ok=True)
        return output, root

    def test_matching_version_passes(self) -> None:
        """The folder of the shipped version is enough."""
        output, root = self.make_case([{"name": "Microsoft.NETCore.App", "version": "10.0.2"}], ["dotnet-runtime-10.0.2", "godot-4.7.2"])
        self.assertEqual([], export.find_notice_problems(output, root))

    def test_missing_version_folder_is_reported(self) -> None:
        """A runtime of another version leaves its notices missing."""
        output, root = self.make_case([{"name": "Microsoft.NETCore.App", "version": "10.0.3"}], ["dotnet-runtime-10.0.2"])
        problems = export.find_notice_problems(output, root)
        self.assertEqual(1, len(problems))
        self.assertIn("10.0.3", problems[0])

    def test_two_runtime_folders_are_reported(self) -> None:
        """An old folder left beside the new one fails the check."""
        output, root = self.make_case(
            [{"name": "Microsoft.NETCore.App", "version": "10.0.2"}], ["dotnet-runtime-10.0.2", "dotnet-runtime-10.0.1"]
        )
        self.assertEqual(1, len(export.find_notice_problems(output, root)))

    def test_missing_runtime_config_is_reported(self) -> None:
        """No runtime configuration means the version is unknown."""
        output, root = self.make_case(None, ["dotnet-runtime-10.0.2"])
        self.assertEqual(1, len(export.find_notice_problems(output, root)))

    def test_second_framework_is_reported(self) -> None:
        """A framework other than the base runtime has notices that licenses/ does not hold."""
        output, root = self.make_case(
            [{"name": "Microsoft.NETCore.App", "version": "10.0.2"}, {"name": "Microsoft.WindowsDesktop.App", "version": "10.0.2"}],
            ["dotnet-runtime-10.0.2"],
        )
        problems = export.find_notice_problems(output, root)
        self.assertEqual(1, len(problems))
        self.assertIn("WindowsDesktop", problems[0])


class AllMapsTests(unittest.TestCase):
    """What ``--maps all`` names."""

    def make_generated(self, regions: list[str], elevations: list[str]) -> Path:
        """Makes a generated tree with the region folders and elevation packs given."""
        holder = tempfile.TemporaryDirectory()
        self.addCleanup(holder.cleanup)
        generated = Path(holder.name)
        for region in regions:
            (generated / "regions" / region).mkdir(parents=True)
        for map_id in elevations:
            (generated / "elevation" / map_id).mkdir(parents=True)
            (generated / "elevation" / map_id / "elevation_pack.json.zip").write_bytes(b"x")
        return generated

    def test_global_comes_first_then_regions_in_order_without_qa(self) -> None:
        """The fixture folder qa is left out."""
        generated = self.make_generated(["western_europe", "alaska", "qa"], ["global", "alaska", "western_europe"])
        self.assertEqual(["global", "alaska", "western_europe"], export.parse_maps("all", generated))

    def test_region_without_elevation_is_refused(self) -> None:
        """A pack added without its elevation fails loudly."""
        generated = self.make_generated(["alaska"], ["global"])
        with self.assertRaises(ValueError):
            export.all_map_ids(generated)

    def test_elevation_folder_without_a_map_is_refused(self) -> None:
        """An elevation folder that no map owns is a mistake."""
        generated = self.make_generated([], ["global", "ghost"])
        with self.assertRaises(ValueError):
            export.all_map_ids(generated)

    def test_all_mixed_with_names_is_refused(self) -> None:
        """All stands alone."""
        with self.assertRaises(ValueError):
            export.parse_maps("all,global", self.make_generated([], ["global"]))


if __name__ == "__main__":
    unittest.main()
