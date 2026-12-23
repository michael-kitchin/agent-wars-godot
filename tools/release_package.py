"""Build the downloads: export the client with every map, check each folder, archive it and sum the archives.

Run it as ``python -m tools.release_package --tag v0.1.0-preview.1`` or ``--untagged <commit sha>``. ``--platform``
picks ``windows``, ``linux``, ``macos`` or ``all`` (the default). It needs ``GODOT_PATH`` and the 4.7.2 mono export
templates, like ``tools.export_client``. It uses only the standard library.
"""

from __future__ import annotations

import argparse
import fnmatch
import re
import shutil
import sys
from dataclasses import dataclass
from pathlib import Path
from typing import Final

from tools import export_client
from tools.export_platforms import PLATFORMS, WINDOWS, ExportPlatform, platform_for
from tools.generated_packs import PackError, read_checksums, sha256_of
from tools.release_archive import (
    TAR_SUFFIX,
    archive_names,
    relative_files,
    write_macos_zip,
    write_tar_gz,
    write_zip,
)

REPO_ROOT: Final[Path] = export_client.REPO_ROOT
PROJECT_FILE: Final[Path] = REPO_ROOT / "AgentWars.Godot" / "project.godot"
DEFAULT_OUTPUT: Final[Path] = export_client.DIST_DIR / "release"
SUMS_FILE_NAME: Final[str] = "SHA256SUMS.txt"
MINIMUM_SHA_LENGTH: Final[int] = 7
# Files that every package must hold whatever the platform, as patterns relative to the package folder. A pattern
# with ``*`` must match exactly one file.
COMMON_REQUIRED_PATTERNS: Final[tuple[str, ...]] = (
    "LICENSE",
    "THIRD-PARTY-NOTICES.md",
    "OFL.txt",
    "README.md",
    "DEDICATED-HOST.md",
    "dedicated-host.json",
    "licenses/godot-*/COPYRIGHT.txt",
    "licenses/dotnet-runtime-*/THIRD-PARTY-NOTICES.TXT",
    "data/generated/SHA256SUMS",
)
ASSEMBLY_PATTERN_NAME: Final[str] = export_client.ASSEMBLY_NAME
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


def required_patterns(platform: ExportPlatform) -> list[tuple[str, int]]:
    """
    Why this exists:
        The program, its pack, the client's assembly and the host sit in places that differ by platform, and a
        universal macOS app holds one data folder for each architecture.
    When to use:
        By ``find_package_problems``.
    What to expect:
        Each required pattern with the number of files that must match it: one for a program, a pack and a plain file,
        and the platform's data folder count for the assembly and the host.
    """
    data = platform.data_folder_glob
    return [
        (platform.program, 1),
        (platform.pack_file, 1),
        (f"{data}/{ASSEMBLY_PATTERN_NAME}", platform.data_folder_count),
        (f"{data}/{platform.host_program}", platform.data_folder_count),
        *((pattern, 1) for pattern in COMMON_REQUIRED_PATTERNS),
    ]


# The patterns that a Windows package must hold, for the tests and for the single-platform default.
REQUIRED_PATTERNS: Final[tuple[str, ...]] = tuple(pattern for pattern, _ in required_patterns(WINDOWS))


def package_name(version: str, untagged_sha: str | None, platform: ExportPlatform = WINDOWS) -> str:
    """
    Why this exists:
        One place decides the names of the folder, the archive and its top folder.
    When to use:
        Before exporting.
    What to expect:
        ``AgentWars-<version>-<platform and architecture>``, with ``untagged-<first 7 of the sha>`` after the version
        for a build without a tag. It has no extension: ``archive_file_name`` adds it.
    """
    kind = platform.archive_suffix.split(".", 1)[0]
    if untagged_sha is None:
        return f"AgentWars-{version}-{kind}"
    return f"AgentWars-{version}-untagged-{untagged_sha[:MINIMUM_SHA_LENGTH].lower()}-{kind}"


def archive_file_name(name: str, platform: ExportPlatform = WINDOWS) -> str:
    """The file name of a platform's archive: the package name and the extension of the platform's suffix."""
    return f"{name}.{platform.archive_suffix.split('.', 1)[1]}"


def package_files(folder: Path, platform: ExportPlatform = WINDOWS) -> list[str]:
    """
    Why this exists:
        The macOS app is inside Godot's zip until the archive is written, so its files are read from the zip's names.
    When to use:
        By ``find_package_problems``.
    What to expect:
        Every file of the package, relative with forward slashes, in ordinal order. For a zipped export Godot's zip
        itself is left out and the names inside it are added, because the download holds the app and not the zip.
    """
    files = relative_files(folder)
    if platform.zipped_export:
        files = sorted([*(name for name in files if name != platform.export_file), *export_client.export_names(folder, platform)])
    return files


def find_package_problems(folder: Path, maps: list[str], platform: ExportPlatform = WINDOWS) -> list[str]:
    """
    Why this exists:
        Decide whether a folder is a complete, clean release before anything is zipped.
    When to use:
        After the export and the README copy.
    What to expect:
        Every reason the folder is not a release, in a stable order. Empty when it is. It names paths and
        patterns, never file contents.
    """
    files = package_files(folder, platform)
    lowered = {name: name.lower() for name in files}
    problems: list[str] = []
    for pattern, expected in required_patterns(platform):
        matched = sum(1 for name in files if fnmatch.fnmatchcase(name, pattern))
        if matched == 0:
            problems.append(f"Missing file: {pattern}")
        elif matched != expected:
            problems.append(
                f"More than one file matches: {pattern}" if expected == 1 else f"{matched} files match {pattern}, not {expected}."
            )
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


def write_archive(folder: Path, archive_path: Path, platform: ExportPlatform) -> None:
    """
    Why this exists:
        Pick the writer that the platform's download needs: a tar for Linux, Godot's own entries for macOS, a zip for Windows.
    When to use:
        After ``find_package_problems`` returns nothing.
    What to expect:
        The archive at ``archive_path``, below a top folder named like it.
    """
    if archive_path.name.endswith(TAR_SUFFIX):
        write_tar_gz(folder, archive_path, platform)
    elif platform.zipped_export:
        write_macos_zip(folder, platform.export_file, archive_path)
    else:
        write_zip(folder, archive_path)


def write_sums(archives: Path | list[Path], sums_path: Path) -> str:
    """
    Why this exists:
        Let a player check the downloads with ``sha256sum -c`` or PowerShell's ``Get-FileHash``.
    When to use:
        After every archive is written.
    What to expect:
        ``<sha256 hex>  <archive file name>`` and a line feed for each archive, in the given order, in ``sums_path``.
        Returns the hex sum of the first archive.
    """
    paths = [archives] if isinstance(archives, Path) else archives
    digests = [(sha256_of(path), path.name) for path in paths]
    with sums_path.open("w", encoding="utf-8", newline="\n") as stream:
        for digest, name in digests:
            stream.write(f"{digest}  {name}\n")
    return digests[0][0]


def build_parser() -> argparse.ArgumentParser:
    """The command line."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=DEFAULT_OUTPUT)
    parser.add_argument("--clean", action="store_true")
    parser.add_argument(
        "--platform", default="all", help=f"One of {', '.join(p.key for p in PLATFORMS)}, or all. Default: %(default)s."
    )
    parser.add_argument("--no-picture", action="store_true", help="Skip the window check, for a machine with no GPU.")
    name = parser.add_mutually_exclusive_group()
    name.add_argument("--tag", help="The tag being built. It must be 'v' and the project's version.")
    name.add_argument("--untagged", metavar="SHA", help="Build without a tag, named by this commit.")
    return parser


@dataclass(frozen=True)
class BuildSettings:
    """What every platform's build shares: the output folder, the version, the untagged sha, the maps and whether to draw."""

    output: Path
    version: str
    untagged: str | None
    maps: list[str]
    draw_picture: bool


def build_platform(platform: ExportPlatform, settings: BuildSettings) -> tuple[Path | None, list[str]]:
    """
    Why this exists:
        Export, check and archive one platform, so that ``--platform all`` can build every platform before it fails.
    When to use:
        By ``main``, once for each platform.
    What to expect:
        The archive and no problems, or no archive and the platform's problems, each prefixed with its key.
    """
    name = package_name(settings.version, settings.untagged, platform)
    folder = settings.output / name
    problems = export_client.export_client(folder, settings.maps, False, settings.draw_picture, platform)
    if not problems:
        shutil.copy2(REPO_ROOT / "README.md", folder / "README.md")
        problems = find_package_problems(folder, settings.maps, platform)
    if problems:
        return None, [f"{platform.key}: {problem}" for problem in problems]
    archive_path = settings.output / archive_file_name(name, platform)
    write_archive(folder, archive_path, platform)
    return archive_path, []


def main(argv: list[str] | None = None) -> int:
    """Build the packages and return the exit code: 0 built, 1 refused or failed, 2 bad usage."""
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")  # type: ignore[attr-defined]
    parser = build_parser()
    options = parser.parse_args(argv)
    if not options.tag and not options.untagged:
        parser.print_usage()
        print("Give --tag or --untagged, so that a download is never unnamed.")
        return 2
    try:
        platforms = list(PLATFORMS) if options.platform == "all" else [platform_for(options.platform)]
        version = read_project_version(PROJECT_FILE)
        maps = export_client.parse_maps("all")
    except ValueError as error:
        print(error)
        return 1
    refusal = check_tag(options.tag, version) if options.tag else check_untagged(options.untagged)
    if refusal:
        print(refusal)
        return 1
    output = options.output.resolve()
    refusal = export_client.prepare_output(output, options.clean)
    if refusal:
        print(refusal)
        return 1
    settings = BuildSettings(output, version, options.untagged, maps, not options.no_picture)
    archives: list[Path] = []
    problems: list[str] = []
    for platform in platforms:
        archive_path, platform_problems = build_platform(platform, settings)
        problems.extend(platform_problems)
        if archive_path:
            archives.append(archive_path)
    if problems:
        print("PACKAGE FAILED")
        for problem in problems:
            print(f"- {problem}")
        return 1
    sums_path = output / SUMS_FILE_NAME
    write_sums(archives, sums_path)
    for archive_path in archives:
        print(f"Package: {archive_path}")
    print(f"Sums: {sums_path}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
