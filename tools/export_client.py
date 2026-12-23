"""Export the Godot client for Windows, Linux or macOS and prove that the export holds what it should.

Run it as ``python -m tools.export_client``, with ``--platform linux`` or ``--platform macos`` for the others. It needs
``GODOT_PATH`` and the 4.7.2 mono export templates (see AGENTS.md, Godot Setup). Only the Windows program is started on a
Windows machine: the other two are exported and checked, and the clean-machine tool starts the Linux one.
"""

from __future__ import annotations

import argparse
import json
import fnmatch
import os
import shutil
import subprocess
import sys
import tempfile
import zipfile
from pathlib import Path
from typing import Final

from tools.check_scene import QUIT_AFTER_FRAMES, find_problems, scratch_environment
from tools.export_platforms import PLATFORMS, WINDOWS, ExportPlatform, platform_for
from tools.export_process import ANSI_PATTERN, run_export
from tools.generated_packs import region_ids
from tools.repo_paths import REPOSITORY_ROOT

REPO_ROOT: Final[Path] = REPOSITORY_ROOT
CLIENT_DIR: Final[Path] = REPO_ROOT / "AgentWars.Godot"
DIST_DIR: Final[Path] = REPO_ROOT / "dist"
DEFAULT_OUTPUT: Final[Path] = DIST_DIR / WINDOWS.key
PROGRAM_NAME: Final[str] = WINDOWS.program
CONSOLE_PROGRAM_NAME: Final[str] = "AgentWars.console.exe"
ASSEMBLY_NAME: Final[str] = "AgentWars.Godot.dll"
EXPORT_TIME_LIMIT_SECONDS: Final[int] = 600
START_TIME_LIMIT_SECONDS: Final[int] = 60
PICTURE_TIME_LIMIT_SECONDS: Final[int] = 180
GENERATED_DIR: Final[Path] = REPO_ROOT / "data" / "generated"
DEFAULT_MAPS: Final[str] = "global,western_europe"
GLOBAL_MAP_ID: Final[str] = "global"
# Packs that GameMapLoader reads for the global map, relative to data/generated.
# Source: PackPaths in AgentWars.Core/Maps, with resolution 1 strategic and 4 tactical.
GLOBAL_MAP_FILES: Final[tuple[str, ...]] = (
    "terrain_res1_metadata.json.zip",
    "terrain_res4_metadata.json.zip",
    "terrain_res1_naming.json.zip",
    "terrain_res4_naming.json.zip",
    "terrain_res1_landmass.json.zip",
    "terrain_res1_weather.json.zip",
    "terrain_res4_road_rail_sides.json.zip",
)
# Packs that GameMapLoader reads for a region, relative to data/generated/regions/<id>.
REGION_MAP_FILES: Final[tuple[str, ...]] = (
    "region_manifest.json.zip",
    "terrain_res_s_metadata.json.zip",
    "terrain_res_t_metadata.json.zip",
    "terrain_res_s_naming.json.zip",
    "terrain_res_t_naming.json.zip",
    "terrain_res_s_landmass.json.zip",
    "terrain_res_s_weather.json.zip",
    "terrain_res_t_origin_units.json.zip",
    "terrain_res_t_road_rail_sides.json.zip",
)
# Packs of the lines over the ground and the names on it, which the client reads next to the map's own packs.
# The borders and the place names are shared by every map, the roads and railways belong to one.
SHARED_LINE_FILES: Final[tuple[str, ...]] = (
    "basemap/vectors/admin_borders.json.zip",
    "basemap/vectors/map_labels.json.zip",
)
# Files that a release must carry next to the program, relative to the repository root: the port's license,
# the notices of what it ships, and the license of the fonts, which the OFL requires with every copy of them.
NOTICE_FILES: Final[tuple[str, ...]] = (
    "LICENSE",
    "THIRD-PARTY-NOTICES.md",
    "AgentWars.Godot/Assets/Fonts/OFL.txt",
)
# Instructions for the host with no player, relative to the repository root, and the names they get next to the program.
# The guide's links are absolute, because the copy is read outside the repository.
GUIDE_FILES: Final[tuple[tuple[str, str], ...]] = (
    ("doc/dedicated-host.md", "DEDICATED-HOST.md"),
    ("doc/samples/dedicated-host.json", "dedicated-host.json"),
)
# The folder of vendored engine and runtime notices, relative to the repository root, copied whole into every export.
LICENSES_DIR_NAME: Final[str] = "licenses"
RUNTIME_NOTICES_PREFIX: Final[str] = "dotnet-runtime-"
CLIENT_RUNTIME_CONFIG_NAME: Final[str] = "AgentWars.Godot.runtimeconfig.json"
RUNTIME_FRAMEWORK_NAME: Final[str] = "Microsoft.NETCore.App"
GLOBAL_ROAD_RAIL_FILE: Final[str] = "terrain_res4_road_rail_vectors.json.zip"
REGION_ROAD_RAIL_FILE: Final[str] = "terrain_res_t_road_rail_vectors.json.zip"


def is_cleanable(folder: Path, dist_dir: Path = DIST_DIR) -> bool:
    """
    Why this exists:
        Keep ``--clean`` from deleting anything but a folder of build output.
    When to use:
        Before removing an output folder.
    What to expect:
        True only for a folder strictly below ``dist_dir``.
    """
    resolved = folder.resolve()
    root = dist_dir.resolve()
    return resolved != root and root in resolved.parents


def export_names(folder: Path, platform: ExportPlatform = WINDOWS) -> list[str]:
    """
    Why this exists:
        Give the export check one list of names for a folder export and for a zip export alike.
    When to use:
        After the export command finishes.
    What to expect:
        The files of the export, relative with forward slashes, in ordinal order. For a zipped export (macOS) they are
        the names inside Godot's zip, and a missing or damaged zip gives an empty list.
    """
    if platform.zipped_export:
        try:
            with zipfile.ZipFile(folder / platform.export_file) as archive:
                return sorted(name for name in archive.namelist() if not name.endswith("/"))
        except (OSError, zipfile.BadZipFile):
            return []
    return sorted(path.relative_to(folder).as_posix() for path in folder.rglob("*") if path.is_file())


def find_export_problems(output: str, exit_code: int, folder: Path, platform: ExportPlatform = WINDOWS) -> list[str]:
    """
    Why this exists:
        Decide from the export's text, exit code and files whether it worked, because Godot exits with 0 after errors.
    When to use:
        After the export command finishes.
    What to expect:
        A list of reasons, empty when the export is good. A WARNING or ERROR line passes only when the platform lists its
        exact text as harmless. The program and the assembly are looked for in the platform's own layout, and the
        assembly must be in as many data folders as the platform has.
    """
    allowed = set(platform.allowed_warnings)
    text = ANSI_PATTERN.sub("", output)
    problems = [
        f"Error line: {line.strip()}"
        for line in find_problems(text)
        if not line.startswith("Missing line:") and line.removeprefix("Error line: ") not in allowed
    ]
    if exit_code != 0:
        problems.append(f"Godot exited with code {exit_code}")
    names = export_names(folder, platform)
    if platform.program not in names:
        problems.append(f"Missing file: {platform.program}")
    assemblies = [name for name in names if name.rsplit("/", 1)[-1] == ASSEMBLY_NAME]
    if not assemblies:
        problems.append(f"Missing file: {ASSEMBLY_NAME} anywhere in the output")
    elif len(assemblies) != platform.data_folder_count:
        problems.append(f"The export holds {len(assemblies)} copies of {ASSEMBLY_NAME}, not {platform.data_folder_count}.")
    return problems


def map_files(map_id: str, generated: Path = GENERATED_DIR) -> list[Path]:
    """
    Why this exists:
        Name every file that one map needs, relative to ``data/generated``, so that an export copies no more.
    When to use:
        Before copying a map's data.
    What to expect:
        The metadata, naming and land mass packs (a region also its manifest and origin units), the road and railway
        pack, the shared border and place name packs, and every file of the map's elevation folder. ``ValueError`` when the map has no elevation pack or a pack is missing.
    """
    if map_id == GLOBAL_MAP_ID:
        packs = [Path(name) for name in (*GLOBAL_MAP_FILES, GLOBAL_ROAD_RAIL_FILE)]
    else:
        packs = [Path("regions") / map_id / name for name in (*REGION_MAP_FILES, REGION_ROAD_RAIL_FILE)]
    packs.extend(Path(name) for name in SHARED_LINE_FILES)
    elevation = generated / "elevation" / map_id
    if not (elevation / "elevation_pack.json.zip").is_file():
        raise ValueError(f"The map '{map_id}' has no elevation pack at {elevation}.")
    missing = [pack for pack in packs if not (generated / pack).is_file()]
    if missing:
        raise ValueError(f"The map '{map_id}' is missing: {', '.join(str(pack) for pack in missing)}.")
    tiles = sorted(path.relative_to(generated) for path in elevation.rglob("*") if path.is_file())
    return [*packs, *tiles]


def copy_map_data(maps: list[str], output: Path, generated: Path = GENERATED_DIR) -> None:
    """
    Why this exists:
        Give the exported program the packs of the maps that it can show, next to itself, where it looks for them.
    When to use:
        After a good export. ``maps`` is empty for ``--maps none``.
    What to expect:
        ``SHA256SUMS`` and each map's files under ``<output>/data/generated``. ``ValueError`` for a bad map.
    """
    if not maps:
        return
    target = output / "data" / "generated"
    target.mkdir(parents=True, exist_ok=True)
    shutil.copy2(generated / "SHA256SUMS", target / "SHA256SUMS")
    for map_id in maps:
        for relative in map_files(map_id, generated):
            destination = target / relative
            destination.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(generated / relative, destination)


def copy_notices(output: Path, root: Path = REPO_ROOT) -> None:
    """
    Why this exists:
        Godot packs the fonts but not their license, and a release must carry the license and the notices.
    When to use:
        After a good export, before the program is started.
    What to expect:
        Each file of ``NOTICE_FILES`` next to the program, under its own name, and the whole ``licenses`` folder
        of the engine's and the runtime's notices, subfolders kept. ``FileNotFoundError`` when one is missing.
    """
    output.mkdir(parents=True, exist_ok=True)
    for relative in NOTICE_FILES:
        shutil.copy2(root / relative, output / Path(relative).name)
    licenses = root / LICENSES_DIR_NAME
    if not licenses.is_dir():
        raise FileNotFoundError(f"The folder {licenses} is missing.")
    shutil.copytree(licenses, output / LICENSES_DIR_NAME, dirs_exist_ok=True)


def read_runtime_configs(output: Path, platform: ExportPlatform = WINDOWS) -> list[str] | None:
    """
    Why this exists:
        Read the client's runtime configuration of every data folder, from the folder or from inside Godot's zip.
    When to use:
        By ``find_notice_problems``.
    What to expect:
        The texts, one for each data folder, or None when the zip cannot be read.
    """
    pattern = f"{platform.data_folder_glob}/{CLIENT_RUNTIME_CONFIG_NAME}"
    if not platform.zipped_export:
        return [path.read_text(encoding="utf-8") for path in sorted(output.glob(pattern))]
    try:
        with zipfile.ZipFile(output / platform.export_file) as archive:
            return [
                archive.read(name).decode("utf-8")
                for name in sorted(archive.namelist())
                if fnmatch.fnmatchcase(name, pattern)
            ]
    except (OSError, zipfile.BadZipFile):
        return None


def copy_guides(output: Path, root: Path = REPO_ROOT) -> None:
    """
    Why this exists:
        A person who runs the host with no window needs its instructions and a sample settings file beside the program.
    When to use:
        After a good export, next to ``copy_notices``.
    What to expect:
        ``DEDICATED-HOST.md`` and ``dedicated-host.json`` next to the program. ``FileNotFoundError`` when a source is missing.
    """
    output.mkdir(parents=True, exist_ok=True)
    for source, name in GUIDE_FILES:
        shutil.copy2(root / source, output / name)


def find_notice_problems(output: Path, root: Path = REPO_ROOT, platform: ExportPlatform = WINDOWS) -> list[str]:
    """
    Why this exists:
        The runtime that an export ships depends on the build machine's SDK, so only the export can say which
        runtime's notices it needs. A stale copy in ``licenses`` must fail the export.
    When to use:
        After a good export, once ``copy_notices`` has run.
    What to expect:
        A list of reasons, empty when ``licenses`` holds exactly one ``dotnet-runtime-<version>`` folder for the
        version in the client's runtime configuration of every data folder and none of them includes another
        framework or another version.
    """
    configs = read_runtime_configs(output, platform)
    if configs is None or len(configs) != platform.data_folder_count:
        found = "an unreadable number of" if configs is None else str(len(configs))
        return [f"The export holds {found} copies of {CLIENT_RUNTIME_CONFIG_NAME}, not {platform.data_folder_count}."]
    problems: list[str] = []
    versions: set[str] = set()
    for text in configs:
        try:
            frameworks = json.loads(text)["runtimeOptions"]["includedFrameworks"]
        except (ValueError, KeyError, TypeError) as error:
            return [f"{CLIENT_RUNTIME_CONFIG_NAME} could not be read: {type(error).__name__}."]
        for framework in frameworks:
            if framework.get("name") != RUNTIME_FRAMEWORK_NAME:
                problems.append(f"The export ships the framework {framework.get('name')}, whose notices licenses/ does not hold.")
        named = [framework.get("version") for framework in frameworks if framework.get("name") == RUNTIME_FRAMEWORK_NAME]
        if len(named) != 1:
            return [*problems, f"{CLIENT_RUNTIME_CONFIG_NAME} names {len(named)} versions of {RUNTIME_FRAMEWORK_NAME}."]
        versions.add(named[0])
    problems = list(dict.fromkeys(problems))
    if len(versions) != 1:
        return [*problems, f"The data folders ship different versions of {RUNTIME_FRAMEWORK_NAME}: {', '.join(sorted(versions))}."]
    version = next(iter(versions))
    folders = sorted(path.name for path in (root / LICENSES_DIR_NAME).glob(f"{RUNTIME_NOTICES_PREFIX}*") if path.is_dir())
    expected = f"{RUNTIME_NOTICES_PREFIX}{version}"
    if folders != [expected]:
        problems.append(
            f"The export ships the .NET runtime {version}, but licenses/ holds {folders or 'no runtime notices'}. "
            f"Update licenses/{expected} from the files of that version's runtime pack."
        )
    return problems


def all_map_ids(generated: Path = GENERATED_DIR) -> list[str]:
    """
    Why this exists:
        Let ``--maps all`` export every map that has an elevation pack, without a list that goes stale.
    When to use:
        When ``--maps`` is ``all``.
    What to expect:
        ``global`` first, then every region in ordinal order. The ``qa`` fixture folder is left out, because
        ``region_ids`` leaves it out. ``ValueError`` when a region has no elevation pack, or when an
        elevation folder names a map that is neither the global map nor a region.
    """
    regions = region_ids(generated)
    known = {GLOBAL_MAP_ID, *regions}
    elevation = generated / "elevation"
    problems = [
        f"The map '{map_id}' has no elevation pack at {elevation / map_id}."
        for map_id in [GLOBAL_MAP_ID, *regions]
        if not (elevation / map_id / "elevation_pack.json.zip").is_file()
    ]
    if elevation.is_dir():
        problems.extend(
            f"The elevation folder '{path.name}' belongs to no map."
            for path in sorted(elevation.iterdir())
            if path.is_dir() and path.name not in known
        )
    if problems:
        raise ValueError(" ".join(problems))
    return [GLOBAL_MAP_ID, *regions]


def parse_maps(text: str, generated: Path = GENERATED_DIR) -> list[str]:
    """
    Why this exists:
        Read ``--maps``, where ``none`` means no map and ``all`` means every map.
    When to use:
        On the argument's text.
    What to expect:
        A list of IDs without duplicates, in the given order. ``ValueError`` when ``all`` is mixed with other names.
    """
    names = [name.strip() for name in text.split(",") if name.strip()]
    if names == ["none"]:
        return []
    if "all" in names:
        if names != ["all"]:
            raise ValueError("--maps all cannot be combined with other names.")
        return all_map_ids(generated)
    return list(dict.fromkeys(names))


def prepare_output(output: Path, clean: bool, platform: ExportPlatform = WINDOWS) -> str | None:
    """
    Why this exists:
        Refuse to mix a new export with old files.
    When to use:
        Before exporting.
    What to expect:
        None when the folder is ready, or a message saying why not. An old export whose program is still
        open stays whole, because a running program cannot be opened for writing, and that is tried first.
    """
    if output.exists() and any(output.iterdir()):
        if not clean:
            return f"{output} is not empty. Use --clean to replace it."
        if not is_cleanable(output):
            return f"--clean only removes folders under {DIST_DIR}."
        try:
            for program in (output / platform.export_file, output / CONSOLE_PROGRAM_NAME):
                if program.is_file():
                    program.open("r+b").close()
            shutil.rmtree(output)
        except OSError as error:
            return f"{output} could not be replaced. Is the exported program still open? {error}"
    output.mkdir(parents=True, exist_ok=True)
    return None


def run_godot(
    godot_path: str, arguments: list[str], time_limit: int, environment: dict[str, str] | None = None
) -> tuple[str, int]:
    """
    Why this exists:
        Run one program and hand back its combined output and exit code.
    When to use:
        For the start check and the picture of an exported program.
    What to expect:
        An exit code of -1 and the text so far when the time limit passes, or a message when the program cannot start.
        ``environment`` replaces the inherited one when given.
    """
    try:
        result = subprocess.run(
            [godot_path, *arguments],
            capture_output=True,
            text=True,
            encoding="utf-8",
            errors="replace",
            timeout=time_limit,
            check=False,
            env=environment,
        )
    except subprocess.TimeoutExpired as expired:
        text = (expired.stdout or b"")
        if isinstance(text, bytes):
            text = text.decode("utf-8", errors="replace")
        return f"{text}\nTimed out after {time_limit} seconds.", -1
    except OSError as error:
        return f"Could not start {godot_path}: {error}", -1
    return result.stdout + "\n" + result.stderr, result.returncode


def exported_program(output: Path) -> Path:
    """
    Why this exists:
        A debug export holds a console program that returns its output, and a release export holds only the
        window program, so every check that starts the client picks the one that is there.
    When to use:
        Before starting an exported Windows program.
    What to expect:
        ``AgentWars.console.exe`` when the folder has it, otherwise ``AgentWars.exe``.
    """
    console = output / CONSOLE_PROGRAM_NAME
    return console if console.is_file() else output / PROGRAM_NAME


def start_exported_program(output: Path) -> list[str]:
    """
    Why this exists:
        Prove that the exported program runs, which is what an export is for.
    When to use:
        After a good export.
    What to expect:
        A list of reasons the start failed, empty when it printed the ready line and no error.
    """
    program = exported_program(output)
    # The exported client keeps its settings, key and logs in the user's profile, so it starts with a scratch one.
    with tempfile.TemporaryDirectory(prefix="agent-wars-export-") as profile:
        text, code = run_godot(
            str(program),
            ["--headless", "--quit-after", str(QUIT_AFTER_FRAMES)],
            START_TIME_LIMIT_SECONDS,
            scratch_environment(Path(profile)),
        )
    print(text)
    problems = find_problems(text)
    if code != 0:
        problems.append(f"The exported program exited with code {code}")
    return problems


def take_picture(output: Path, map_id: str) -> list[str]:
    """
    Why this exists:
        Prove that the exported program opens a window and draws a map, which a headless start cannot show.
    When to use:
        After the headless start, when the map's data was copied.
    What to expect:
        A list of reasons, empty when the picture was written and the output holds no error line.
    """
    program = exported_program(output)
    with tempfile.TemporaryDirectory() as folder:
        picture = Path(folder) / "start_check.png"
        text, code = run_godot(
            str(program),
            ["--resolution", "960x540", "--", f"map={map_id}", f"screenshot={picture}"],
            PICTURE_TIME_LIMIT_SECONDS,
            scratch_environment(Path(folder) / "profile"),
        )
        print(text)
        problems = [line for line in find_problems(text) if not line.startswith("Missing line:")]
        if code != 0:
            problems.append(f"The exported program exited with code {code} while drawing {map_id}")
        if not picture.is_file() or picture.stat().st_size == 0:
            problems.append(f"The exported program wrote no picture of {map_id}")
    return problems


def export_client(
    output: Path, maps: list[str], clean: bool, draw_picture: bool = True, platform: ExportPlatform = WINDOWS
) -> list[str]:
    """
    Why this exists:
        Run the whole export so that the command line and the release package share one path.
    When to use:
        From ``main`` and from ``tools.release_package``.
    What to expect:
        The problems, an empty list when the export passed. ``draw_picture=False`` skips the window check, for
        a machine with no GPU. The program is started and drawn only when this machine can run the platform's
        program. The export's own text is printed as it goes.
    """
    godot_path = os.environ.get("GODOT_PATH")
    if not godot_path:
        return ["GODOT_PATH is not set. Point it at the Godot console program."]
    output = output.resolve()
    refusal = prepare_output(output, clean, platform)
    if refusal:
        return [refusal]
    text, code = run_export(
        godot_path,
        ["--headless", "--path", str(CLIENT_DIR), "--export-release", platform.preset, str(output / platform.export_file)],
        platform,
        EXPORT_TIME_LIMIT_SECONDS,
        output,
    )
    print(text)
    problems = find_export_problems(text, code, output, platform)
    if not problems:
        copy_map_data(maps, output)
        copy_notices(output)
        copy_guides(output)
        problems = find_notice_problems(output, platform=platform)
    if problems:
        return problems
    if not platform.runs_here:
        print(f"The {platform.key} program was not started on this machine.")
        return []
    problems = start_exported_program(output)
    if not problems and maps and draw_picture:
        problems = take_picture(output, maps[0])
    return problems


def main() -> int:
    """Export, check the files, start the program, and return the exit code."""
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")  # type: ignore[attr-defined]
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--platform", default=WINDOWS.key, help=f"One of {', '.join(p.key for p in PLATFORMS)}. Default: %(default)s.")
    parser.add_argument("--output", type=Path, help="The export folder. Default: dist/<platform>.")
    parser.add_argument("--clean", action="store_true")
    parser.add_argument(
        "--maps",
        default=DEFAULT_MAPS,
        help="Comma separated map IDs whose packs are copied next to the program, 'all' for every map, or 'none'. Default: %(default)s.",
    )
    parser.add_argument("--no-picture", action="store_true", help="Skip the window check, for a machine with no GPU.")
    options = parser.parse_args()

    try:
        platform = platform_for(options.platform)
        maps = parse_maps(options.maps)
        for map_id in maps:
            map_files(map_id)
    except ValueError as error:
        print(error)
        return 1
    output = options.output or DIST_DIR / platform.key
    problems = export_client(output, maps, options.clean, not options.no_picture, platform)
    if problems:
        print("EXPORT FAILED")
        for problem in problems:
            print(f"- {problem}")
        return 1
    print(f"Export passed: {output.resolve()}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
