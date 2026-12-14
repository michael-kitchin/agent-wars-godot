"""Builds the flag picture and its index from the reference's flag files.

Purpose: The reference holds about 2,080 flag files and 80 MB, and the map packs can name only a part of the subdivisions.
         This tool draws every country flag and the subdivision flags that a pack names into one small picture.
When to use: Run by hand as ``python -m tools.flag_atlas.build --reference <clone>``. It is needed only when the codes in the
             map packs or the reference tag change. A normal build and the pull request checks never run it.
Expected outcome: Writes ``AgentWars.Godot/Assets/Flags/flags.png`` and ``AgentWars.Presentation/Style/flags.json``.
                  Exits 0 on success, and 1 with nothing written when a flag cannot be drawn or comes out blank.
Exceptions: None.
"""

from __future__ import annotations

import argparse
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import zipfile
from pathlib import Path
from typing import Final, Iterable

REPOSITORY_ROOT: Final[Path] = Path(__file__).resolve().parents[2]
REFERENCE_TAG: Final[str] = "v3.10.3"
REGIONS_FOLDER: Final[Path] = REPOSITORY_ROOT / "data" / "generated" / "regions"
PICTURE_PATH: Final[Path] = REPOSITORY_ROOT / "AgentWars.Godot" / "Assets" / "Flags" / "flags.png"
INDEX_PATH: Final[Path] = REPOSITORY_ROOT / "AgentWars.Presentation" / "Style" / "flags.json"
RENDER_SCRIPT: Final[Path] = Path(__file__).resolve().parent / "render_flags.gd"
BOX_WIDTH: Final[int] = 60
BOX_HEIGHT: Final[int] = 40
COLUMNS: Final[int] = 32
RENDER_TIMEOUT_SECONDS: Final[int] = 300
COUNTRY_FILE: Final[re.Pattern[str]] = re.compile(r"^[a-z]{2}\.svg$")
SUBDIVISION_FILE: Final[re.Pattern[str]] = re.compile(r"^[a-z]{2}-[a-z0-9]+\.svg$")


def codes_in_manifests(manifests: Iterable[dict]) -> set[str]:
    """Returns the uppercase subdivision codes (``iso_3166_2``) that the manifests' origin areas name."""
    found: set[str] = set()
    for manifest in manifests:
        for area in manifest.get("origin_units") or []:
            code = area.get("iso_3166_2")
            if code:
                found.add(str(code).upper())
    return found


def select_codes(country_files: Iterable[str], subdivision_files: Iterable[str], used: set[str]) -> tuple[list[str], list[str]]:
    """Picks every country flag and the subdivision flags whose code is in ``used``, each in ordinal order."""
    countries = sorted(Path(name).stem.upper() for name in country_files if COUNTRY_FILE.match(name))
    subdivisions = sorted(
        code for code in (Path(name).stem.upper() for name in subdivision_files if SUBDIVISION_FILE.match(name)) if code in used
    )
    return countries, subdivisions


def read_manifests() -> list[dict]:
    """Reads every regional manifest in the repository's map packs."""
    manifests: list[dict] = []
    for pack in sorted(REGIONS_FOLDER.glob("*/region_manifest.json.zip")):
        with zipfile.ZipFile(pack) as archive:
            manifests.append(json.loads(archive.read(archive.namelist()[0])))
    return manifests


def extract_flags(reference: Path, target: Path) -> None:
    """Copies the reference's flag files at the pinned tag into ``target``."""
    archive = target / "flags.tar"
    subprocess.run(
        ["git", "-C", str(reference), "archive", "--format=tar", f"--output={archive}", REFERENCE_TAG, "static/flags", "static/flag-unknown.svg"],
        check=True,
    )
    shutil.unpack_archive(str(archive), str(target), "tar")


def write_project(folder: Path) -> None:
    """Makes the small Godot project that runs the drawing script, with file logging off."""
    (folder / "project.godot").write_text(
        'config_version=5\n\n[application]\nconfig/name="flag atlas"\n\n[debug]\nfile_logging/enable_file_logging=false\n',
        encoding="utf-8",
    )


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--reference", required=True, type=Path, help="A clone of the reference repository.")
    parser.add_argument("--godot", type=Path, default=os.environ.get("GODOT_PATH"), help="The Godot console program.")
    options = parser.parse_args(argv)
    if not options.godot:
        print("Set GODOT_PATH or pass --godot.", file=sys.stderr)
        return 1

    manifests = read_manifests()
    if not manifests:
        print("No regional map pack found in data/generated/regions.", file=sys.stderr)
        return 1

    with tempfile.TemporaryDirectory(prefix="flag_atlas_") as temporary:
        work = Path(temporary)
        source = work / "source"
        source.mkdir()
        extract_flags(options.reference, source)
        flags = source / "static" / "flags"
        subdivision_folder = flags / "subdivisions"
        countries, subdivisions = select_codes(
            [entry.name for entry in flags.iterdir()], [entry.name for entry in subdivision_folder.iterdir()], codes_in_manifests(manifests)
        )
        rows = ["\t".join(["", str(source / "static" / "flag-unknown.svg")])]
        rows += [f"{code}\t{flags / (code.lower() + '.svg')}" for code in countries]
        rows += [f"{code}\t{subdivision_folder / (code.lower() + '.svg')}" for code in subdivisions]
        listing = work / "list.tsv"
        listing.write_bytes(("\n".join(rows) + "\n").encode("utf-8"))
        project = work / "project"
        project.mkdir()
        write_project(project)
        picture = work / "flags.png"
        result = subprocess.run(
            [str(options.godot), "--headless", "--path", str(project), "--script", str(RENDER_SCRIPT), "--", str(listing), str(picture), str(COLUMNS)],
            capture_output=True,
            text=True,
            timeout=RENDER_TIMEOUT_SECONDS,
        )
        failed = [line for line in result.stdout.splitlines() if line.startswith("FAIL")]
        if result.returncode != 0 or failed or not picture.exists():
            print("The flags could not be drawn:", *failed, result.stderr[-500:], sep="\n", file=sys.stderr)
            return 1
        index = {"width": BOX_WIDTH, "height": BOX_HEIGHT, "columns": COLUMNS, "codes": [row.split("\t")[0] for row in rows]}
        PICTURE_PATH.parent.mkdir(parents=True, exist_ok=True)
        INDEX_PATH.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(picture, PICTURE_PATH)
        INDEX_PATH.write_text(json.dumps(index, indent=2) + "\n", encoding="utf-8", newline="\n")
        print(f"Wrote {len(rows)} flags: {len(countries)} countries, {len(subdivisions)} subdivisions.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
