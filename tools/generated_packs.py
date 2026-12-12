"""Checks, unpacks and zips the generated map packs in ``data/generated``.

Purpose: Replaces the reference's extract and zip scripts, and adds a checksum list so that a damaged pack is found.
When to use: Run ``python -m tools.generated_packs <command>`` from the repository root.
Expected outcome: Each command exits 0 on success and 1 on any problem.
Exceptions: None. Problems are printed and turned into the exit code.
"""

from __future__ import annotations

import argparse
import hashlib
import sys
import zipfile
from dataclasses import dataclass
from pathlib import Path
from typing import Final, Iterable, Sequence

REPOSITORY_ROOT: Final[Path] = Path(__file__).resolve().parents[1]
DEFAULT_GENERATED_ROOT: Final[Path] = REPOSITORY_ROOT / "data" / "generated"
CHECKSUM_FILE_NAME: Final[str] = "SHA256SUMS"
PACK_SUFFIXES: Final[tuple[str, ...]] = (".zip", ".webp")
REGIONS_FOLDER: Final[str] = "regions"
QA_FOLDER: Final[str] = "qa"

# From the reference build's global generated-data manifest at tag v3.10.3.
GLOBAL_JSON_FILES: Final[tuple[str, ...]] = (
    "terrain_res1_metadata.json",
    "terrain_res4_metadata.json",
    "terrain_res1_naming.json",
    "terrain_res4_naming.json",
    "terrain_res1_landmass.json",
    "terrain_res1_weather.json",
    "terrain_res4_road_rail_sides.json",
    "terrain_res4_road_rail_vectors.json",
)

# From the reference build's regional manifest at tag v3.10.3.
REGIONAL_JSON_FILES: Final[tuple[str, ...]] = (
    "region_manifest.json",
    "terrain_res_s_metadata.json",
    "terrain_res_t_metadata.json",
    "terrain_res_s_naming.json",
    "terrain_res_t_naming.json",
    "terrain_res_s_landmass.json",
    "terrain_res_s_weather.json",
    "terrain_res_t_road_rail_sides.json",
    "terrain_res_t_road_rail_vectors.json",
    "terrain_res_t_origin_units.json",
)


class PackError(Exception):
    """A pack problem that stops a command with exit code 1."""


@dataclass(frozen=True)
class Problem:
    """One difference between the checksum list and the files on disk."""

    kind: str
    path: str

    def __str__(self) -> str:
        return f"{self.kind}: {self.path}"


def sha256_of(path: Path) -> str:
    """Returns the SHA-256 of a file as lower-case hex."""
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1 << 20), b""):
            digest.update(block)
    return digest.hexdigest()


def pack_files(generated_root: Path) -> list[str]:
    """Lists every zip and WebP file under the root, relative, with forward slashes, in ordinal order."""
    names = [
        path.relative_to(generated_root).as_posix()
        for path in generated_root.rglob("*")
        if path.is_file() and path.suffix in PACK_SUFFIXES
    ]
    return sorted(names)


def read_checksums(generated_root: Path) -> dict[str, str]:
    """Reads ``SHA256SUMS`` into a map from relative path to hex digest."""
    sums_path = generated_root / CHECKSUM_FILE_NAME
    if not sums_path.is_file():
        raise PackError(f"{sums_path} is missing")
    entries: dict[str, str] = {}
    for line in sums_path.read_text(encoding="utf-8").split("\n"):
        if not line:
            continue
        digest, separator, name = line.partition("  ")
        if not separator or len(digest) != 64:
            raise PackError(f"bad line in {CHECKSUM_FILE_NAME}: {line!r}")
        entries[name] = digest
    return entries


def write_checksum_entries(generated_root: Path, entries: dict[str, str]) -> None:
    """Writes the list in sorted order with LF endings."""
    text = "".join(f"{entries[name]}  {name}\n" for name in sorted(entries))
    with (generated_root / CHECKSUM_FILE_NAME).open("w", encoding="utf-8", newline="\n") as stream:
        stream.write(text)


def verify(generated_root: Path = DEFAULT_GENERATED_ROOT) -> list[Problem]:
    """Compares every pack with the checksum list and returns the problems."""
    expected = read_checksums(generated_root)
    actual = set(pack_files(generated_root))
    problems: list[Problem] = []
    for name in sorted(expected):
        if name not in actual:
            problems.append(Problem("missing", name))
        elif sha256_of(generated_root / name) != expected[name]:
            problems.append(Problem("changed", name))
    problems.extend(Problem("unlisted", name) for name in sorted(actual - expected.keys()))
    return problems


def write_checksums(generated_root: Path = DEFAULT_GENERATED_ROOT) -> int:
    """Rewrites the checksum list from the files on disk and returns the number of entries."""
    entries = {name: sha256_of(generated_root / name) for name in pack_files(generated_root)}
    write_checksum_entries(generated_root, entries)
    return len(entries)


def region_ids(generated_root: Path) -> list[str]:
    """Lists the region folders, which are the folders under ``regions`` except ``qa``."""
    folder = generated_root / REGIONS_FOLDER
    if not folder.is_dir():
        return []
    return sorted(entry.name for entry in folder.iterdir() if entry.is_dir() and entry.name != QA_FOLDER)


def should_extract(zip_path: Path, json_path: Path) -> bool:
    """True unless the JSON exists, is not empty and is not older than its zip."""
    if not json_path.exists() or json_path.stat().st_size <= 0:
        return True
    return zip_path.stat().st_mtime > json_path.stat().st_mtime


def extract_zip(zip_path: Path, json_name: str, expected_hash: str | None) -> None:
    """Extracts the one member of a pack after checking its checksum and its shape."""
    if expected_hash is None:
        raise PackError(f"{zip_path.name} is not in {CHECKSUM_FILE_NAME}")
    if sha256_of(zip_path) != expected_hash:
        raise PackError(f"bad checksum: {zip_path}")
    with zipfile.ZipFile(zip_path) as archive:
        names = archive.namelist()
        if names != [json_name]:
            raise PackError(f"{zip_path} must hold exactly {json_name}, not {names}")
        target = zip_path.with_name(json_name)
        temporary = zip_path.with_name(json_name + ".part")
        try:
            with archive.open(json_name) as source, temporary.open("wb") as destination:
                for block in iter(lambda: source.read(1 << 20), b""):
                    destination.write(block)
            temporary.replace(target)
        finally:
            # Git does not ignore this name, so a failed extraction must not leave it behind.
            temporary.unlink(missing_ok=True)


def unpack(generated_root: Path = DEFAULT_GENERATED_ROOT, regions: Sequence[str] = (), all_regions: bool = False) -> list[Path]:
    """Extracts the global packs, or the packs of the named regions, and returns the files written."""
    known = region_ids(generated_root)
    unknown = [region for region in regions if region not in known]
    if unknown:
        raise PackError(f"unknown region: {', '.join(unknown)}")
    checksums = read_checksums(generated_root)
    targets: list[tuple[Path, str]] = []
    if not regions and not all_regions:
        targets.extend((generated_root, name) for name in GLOBAL_JSON_FILES)
    for region in known if all_regions else regions:
        targets.extend((generated_root / REGIONS_FOLDER / region, name) for name in REGIONAL_JSON_FILES)
    written: list[Path] = []
    for folder, json_name in targets:
        zip_path = folder / f"{json_name}.zip"
        if not zip_path.is_file():
            raise PackError(f"missing: {zip_path}")
        if not should_extract(zip_path, folder / json_name):
            continue
        extract_zip(zip_path, json_name, checksums.get(zip_path.relative_to(generated_root).as_posix()))
        written.append(folder / json_name)
    return written


def write_zip(json_path: Path) -> Path:
    """Writes ``<name>.json.zip`` beside a JSON file, with one deflated member named after it."""
    zip_path = json_path.with_name(json_path.name + ".zip")
    with zipfile.ZipFile(zip_path, "w", compression=zipfile.ZIP_DEFLATED) as archive:
        archive.write(json_path, arcname=json_path.name)
    return zip_path


def update_checksums(generated_root: Path, zip_paths: Iterable[Path]) -> None:
    """Updates the lines of the given packs, and leaves every other line as it is."""
    entries = read_checksums(generated_root) if (generated_root / CHECKSUM_FILE_NAME).is_file() else {}
    for zip_path in zip_paths:
        entries[zip_path.relative_to(generated_root).as_posix()] = sha256_of(zip_path)
    write_checksum_entries(generated_root, entries)


def zip_files(files: Sequence[str], generated_root: Path = DEFAULT_GENERATED_ROOT) -> list[Path]:
    """Zips the named JSON files, each a path relative to the generated folder or a path inside it."""
    sources: list[Path] = []
    for name in files:
        candidate = Path(name)
        path = candidate.resolve() if candidate.is_absolute() or candidate.exists() else generated_root / name
        try:
            path.resolve().relative_to(generated_root.resolve())
        except ValueError as error:
            raise PackError(f"{name} is outside {generated_root}") from error
        if path.suffix != ".json" or not path.is_file():
            raise PackError(f"missing or not a JSON file: {name}")
        sources.append(path.resolve())
    zipped = [write_zip(source) for source in sources]
    update_checksums(generated_root.resolve(), zipped)
    return zipped


def zip_region(region_id: str, generated_root: Path = DEFAULT_GENERATED_ROOT) -> list[Path]:
    """Zips the files of one region that exist, as the reference does, and updates the checksum list."""
    if region_id not in region_ids(generated_root):
        raise PackError(f"unknown region: {region_id}")
    folder = generated_root / REGIONS_FOLDER / region_id
    sources = [folder / name for name in REGIONAL_JSON_FILES if (folder / name).is_file()]
    if not sources:
        raise PackError(f"region {region_id} has none of its JSON files")
    zipped = [write_zip(source) for source in sources]
    update_checksums(generated_root, zipped)
    return zipped


def build_parser() -> argparse.ArgumentParser:
    """Builds the command line parser."""
    parser = argparse.ArgumentParser(prog="python -m tools.generated_packs", description=__doc__.split("\n")[0])
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("verify", help="check every pack against SHA256SUMS")
    unpack_parser = commands.add_parser("unpack", help="extract the global packs, or the packs of regions")
    unpack_parser.add_argument("--region", action="append", default=[], metavar="ID")
    unpack_parser.add_argument("--all-regions", action="store_true")
    zip_parser = commands.add_parser("zip", help="zip extracted JSON files and update SHA256SUMS")
    zip_parser.add_argument("files", nargs="*")
    zip_parser.add_argument("--region", metavar="ID")
    commands.add_parser("write-checksums", help="rewrite SHA256SUMS from the files on disk")
    return parser


def main(argv: Sequence[str] | None = None) -> int:
    """Runs one command and returns the exit code."""
    args = build_parser().parse_args(argv)
    try:
        if args.command == "verify":
            problems = verify()
            for problem in problems:
                print(problem)
            print("ok" if not problems else f"{len(problems)} problem(s)")
            return 1 if problems else 0
        if args.command == "unpack":
            for path in unpack(regions=args.region, all_regions=args.all_regions):
                print(f"extracted {path.relative_to(DEFAULT_GENERATED_ROOT).as_posix()}")
            return 0
        if args.command == "zip":
            if bool(args.files) == bool(args.region):
                raise PackError("give either FILE... or --region ID")
            zipped = zip_region(args.region) if args.region else zip_files(args.files)
            for path in zipped:
                print(f"zipped {path.name}")
            return 0
        print(f"wrote {write_checksums()} checksums")
        return 0
    except PackError as error:
        print(f"error: {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
