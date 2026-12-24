"""Command line of the picture driver. Run ``python -m tools.doc_shots --scratch <folder> [--only <file>[,<file>]] [--list]``."""

from __future__ import annotations

import argparse
import sys
from pathlib import Path

from PIL import Image

from tools.doc_shots.cropping import make_picture, read_sidecar
from tools.doc_shots.godot_run import run_client
from tools.doc_shots.inputs import make_inputs
from tools.doc_shots.manifest import Shot, ShotError, load_manifest
from tools.repo_paths import REPOSITORY_ROOT

MEDIA = REPOSITORY_ROOT / "doc" / "media"


def check_scratch(scratch: Path) -> Path:
    """Refuses a scratch folder inside the repository, so no temporary file lands in a commit."""
    resolved = scratch.resolve()
    if resolved == REPOSITORY_ROOT or REPOSITORY_ROOT in resolved.parents:
        raise ShotError("The scratch folder must be outside the repository.")
    resolved.mkdir(parents=True, exist_ok=True)
    return resolved


def make_shot(shot: Shot, scratch: Path, inputs: dict[str, list[str]], output: Path) -> str:
    """Makes one picture and returns a line that describes it, with file names only."""
    saved = scratch / "windows" / shot.file
    saved.parent.mkdir(parents=True, exist_ok=True)
    extra = [option for name in shot.inputs for option in inputs[name]]
    run_client(shot, scratch, saved, extra)
    crop, _ = read_sidecar(saved.with_name(saved.name + ".json"), shot)
    with Image.open(saved) as window:
        picture = make_picture(window.convert("RGBA" if shot.kind == "transparent" else "RGB"), crop, shot)
    output.mkdir(parents=True, exist_ok=True)
    picture.save(output / shot.file)
    note = "" if shot.kind != "crop" else f" (target {shot.size[0]}x{shot.size[1]})"
    return f"{shot.file}: {picture.width}x{picture.height}{note}"


def main(argv: list[str] | None = None) -> int:
    """Makes the chosen pictures."""
    parser = argparse.ArgumentParser(prog="python -m tools.doc_shots", description=__doc__)
    parser.add_argument("--scratch", type=Path, help="a folder outside the repository for inputs, profiles and saved windows")
    parser.add_argument("--only", help="a comma-separated list of picture file names")
    parser.add_argument("--list", action="store_true", help="print the manifest and exit")
    parser.add_argument("--output", type=Path, default=MEDIA, help="the folder for the pictures (default: doc/media)")
    args = parser.parse_args(argv)
    try:
        shots = load_manifest()
        if args.list:
            for shot in shots:
                print(f"{shot.file}\t{shot.kind}\t{shot.size[0]}x{shot.size[1]}\t{shot.docshot}")
            return 0
        if args.scratch is None:
            raise ShotError("--scratch is required.")
        if args.only:
            wanted = args.only.split(",")
            unknown = [name for name in wanted if name not in {s.file for s in shots}]
            if unknown:
                raise ShotError(f"{unknown[0]}: there is no such shot in the manifest.")
            shots = [shot for shot in shots if shot.file in wanted]
        scratch = check_scratch(args.scratch)
        inputs = make_inputs(scratch, {name for shot in shots for name in shot.inputs})
        for shot in shots:
            print(make_shot(shot, scratch, inputs, args.output))
    except ShotError as error:
        print(f"doc_shots: {error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
