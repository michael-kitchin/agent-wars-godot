"""Build the Windows download: export the client with every map, check the folder, zip it and sum it.

Run it as ``python -m tools.release_package --tag v0.1.0-preview.1`` or ``--untagged <commit sha>``. It needs
``GODOT_PATH`` and the 4.7.2 mono export templates, like ``tools.export_client``. It uses only the standard library.
"""

from __future__ import annotations

import argparse
import fnmatch
import re
import shutil
import sys
import zipfile
from pathlib import Path
from typing import Final

from tools import export_client
from tools.generated_packs import PackError, read_checksums, sha256_of

REPO_ROOT: Final[Path] = export_client.REPO_ROOT
PROJECT_FILE: Final[Path] = REPO_ROOT / "AgentWars.Godot" / "project.godot"
DEFAULT_OUTPUT: Final[Path] = export_client.DIST_DIR / "release"
SUMS_FILE_NAME: Final[str] = "SHA256SUMS.txt"
MINIMUM_SHA_LENGTH: Final[int] = 7
# Files that every package must hold, as patterns relative to the package folder. A pattern with ``*`` must match exactly one file.
REQUIRED_PATTERNS: Final[tuple[str, ...]] = (
    export_client.PROGRAM_NAME,
    "AgentWars.pck",
    "data_*/AgentWars.Godot.dll",
    "data_*/AgentWars.Host.exe",
    "LICENSE",
    "THIRD-PARTY-NOTICES.md",
    "OFL.txt",
    "README.md",
    "licenses/godot-*/COPYRIGHT.txt",
    "licenses/dotnet-runtime-*/THIRD-PARTY-NOTICES.TXT",
    "data/generated/SHA256SUMS",
)
# Names that a package must never hold: debug symbols, a person's own data, keys, certificates and logs.
FORBIDDEN_PATTERNS: Final[tuple[str, ...]] = (
    "*.pdb",
    "*.agentwars",
    "*.sqlite",
    "*.sqlite3",
    "*.db",
    "commander-key.bin",
    "settings.cfg",
    "*.log",
    ".env*",
    "*.pfx",
    "*.p12",
    "*.pem",
    "*.key",
)


def read_project_version(project_file: Path) -> str:
    """
    Why this exists:
        The tag, the zip's name and the checks all follow the one version in the project file.
    When to use:
        At the start of a package run.
    What to expect:
        The text of ``config/version``. ``ValueError`` when it is missing or empty.
    """
    match = re.search(r'^config/version="(?P<version>[^"]*)"\s*$', project_file.read_text(encoding="utf-8"), re.MULTILINE)
    if not match or not match.group("version").strip():
        raise ValueError(f"{project_file.name} has no config/version.")
    return match.group("version").strip()


def check_tag(tag: str, version: str) -> str | None:
    """
    Why this exists:
        Refuse to build a download whose tag names another version than the project's.
    When to use:
        With ``--tag``.
    What to expect:
        None when ``tag`` is ``v`` and the version, otherwise a refusal message.
    """
    if tag != f"v{version}":
        return f"The tag '{tag}' does not match the project's version: it must be 'v{version}'."
    return None


def check_untagged(sha: str) -> str | None:
    """
    Why this exists:
        Name a build without a tag by its commit, so that it cannot pass for a release.
    When to use:
        With ``--untagged``.
    What to expect:
        None for at least seven hexadecimal characters, otherwise a refusal message.
    """
    if len(sha) < MINIMUM_SHA_LENGTH or not re.fullmatch(r"[0-9a-fA-F]+", sha):
        return f"--untagged needs a commit sha of at least {MINIMUM_SHA_LENGTH} hexadecimal characters."
    return None


def package_name(version: str, untagged_sha: str | None) -> str:
    """
    Why this exists:
        One place decides the names of the folder, the zip and its top folder.
    When to use:
        Before exporting.
    What to expect:
        ``AgentWars-<version>-windows-x86_64``, with ``untagged-<first 7 of the sha>`` after the version for a build without a tag.
    """
    if untagged_sha is None:
        return f"AgentWars-{version}-windows-x86_64"
    return f"AgentWars-{version}-untagged-{untagged_sha[:MINIMUM_SHA_LENGTH].lower()}-windows-x86_64"


def _relative_files(folder: Path) -> list[str]:
    """Every file under the folder, relative, with forward slashes, in ordinal order."""
    return sorted(path.relative_to(folder).as_posix() for path in folder.rglob("*") if path.is_file())


def find_package_problems(folder: Path, maps: list[str]) -> list[str]:
    """
    Why this exists:
        Decide whether a folder is a complete, clean release before anything is zipped.
    When to use:
        After the export and the README copy.
    What to expect:
        Every reason the folder is not a release, in a stable order. Empty when it is. It names paths and
        patterns, never file contents.
    """
    files = _relative_files(folder)
    lowered = {name: name.lower() for name in files}
    problems: list[str] = []
    for pattern in REQUIRED_PATTERNS:
        matched = sum(1 for name in files if fnmatch.fnmatchcase(name, pattern))
        if matched == 0:
            problems.append(f"Missing file: {pattern}")
        elif matched > 1:
            problems.append(f"More than one file matches: {pattern}")
    for map_id in maps:
        pack = f"data/generated/elevation/{map_id}/elevation_pack.json.zip"
        if pack not in files:
            problems.append(f"Missing file: {pack}")
    for name in files:
        leaf = lowered[name].rsplit("/", 1)[-1]
        for pattern in FORBIDDEN_PATTERNS:
            if fnmatch.fnmatchcase(leaf, pattern):
                problems.append(f"Forbidden file: {name} (matches {pattern})")
    problems.extend(_find_pack_problems(folder / "data" / "generated"))
    return problems


def _find_pack_problems(generated: Path) -> list[str]:
    """Compare each copied pack with ``SHA256SUMS``. A listed pack that was not copied is fine."""
    if not (generated / "SHA256SUMS").is_file():
        return []
    try:
        expected = read_checksums(generated)
    except PackError as error:
        return [f"data/generated/SHA256SUMS could not be read: {error}"]
    return [
        f"Damaged pack: data/generated/{name}"
        for name in sorted(expected)
        if (generated / name).is_file() and sha256_of(generated / name) != expected[name]
    ]


def write_zip(folder: Path, zip_path: Path) -> None:
    """
    Why this exists:
        Make the one file that players download.
    When to use:
        After ``find_package_problems`` returns nothing.
    What to expect:
        Every file under ``folder`` in the zip, below a top folder named like the zip, deflated, in ordinal
        order, with forward slashes.
    """
    top = zip_path.stem
    with zipfile.ZipFile(zip_path, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        for name in _relative_files(folder):
            archive.write(folder / name, f"{top}/{name}")


def write_sums(zip_path: Path, sums_path: Path) -> str:
    """
    Why this exists:
        Let a player check the download with ``sha256sum -c`` or PowerShell's ``Get-FileHash``.
    When to use:
        After the zip is written.
    What to expect:
        ``<sha256 hex>  <zip file name>`` and a line feed in ``sums_path``. Returns the hex sum.
    """
    digest = sha256_of(zip_path)
    with sums_path.open("w", encoding="utf-8", newline="\n") as stream:
        stream.write(f"{digest}  {zip_path.name}\n")
    return digest


def build_parser() -> argparse.ArgumentParser:
    """The command line."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=DEFAULT_OUTPUT)
    parser.add_argument("--clean", action="store_true")
    parser.add_argument("--no-picture", action="store_true", help="Skip the window check, for a machine with no GPU.")
    name = parser.add_mutually_exclusive_group()
    name.add_argument("--tag", help="The tag being built. It must be 'v' and the project's version.")
    name.add_argument("--untagged", metavar="SHA", help="Build without a tag, named by this commit.")
    return parser


def main(argv: list[str] | None = None) -> int:
    """Build the package and return the exit code: 0 built, 1 refused or failed, 2 bad usage."""
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")  # type: ignore[attr-defined]
    parser = build_parser()
    options = parser.parse_args(argv)
    if not options.tag and not options.untagged:
        parser.print_usage()
        print("Give --tag or --untagged, so that a download is never unnamed.")
        return 2
    try:
        version = read_project_version(PROJECT_FILE)
        maps = export_client.parse_maps("all")
    except ValueError as error:
        print(error)
        return 1
    refusal = check_tag(options.tag, version) if options.tag else check_untagged(options.untagged)
    if refusal:
        print(refusal)
        return 1
    name = package_name(version, options.untagged)
    output = options.output.resolve()
    refusal = export_client.prepare_output(output, options.clean)
    if refusal:
        print(refusal)
        return 1
    folder = output / name
    problems = export_client.export_client(folder, maps, False, not options.no_picture)
    if not problems:
        shutil.copy2(REPO_ROOT / "README.md", folder / "README.md")
        problems = find_package_problems(folder, maps)
    if problems:
        print("PACKAGE FAILED")
        for problem in problems:
            print(f"- {problem}")
        return 1
    zip_path = output / f"{name}.zip"
    write_zip(folder, zip_path)
    digest = write_sums(zip_path, output / SUMS_FILE_NAME)
    print(f"Package: {zip_path}")
    print(f"SHA-256: {digest}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
