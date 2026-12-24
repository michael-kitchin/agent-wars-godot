"""Download Godot 4.7.2 and its export templates, check both against pinned SHA-512 sums and unpack them.

Run it as ``python -m tools.godot_download --dest <empty folder outside the repository> [--github-env]``. It is meant for
the release workflow, because it downloads about 1 GiB. A machine that already has Godot does not need it. It uses only the
standard library and never writes under the user's application data folder: the export templates go beside the editor,
which Godot reads when a file named ``_sc_`` sits next to the editor program.
"""

from __future__ import annotations

import argparse
import hashlib
import http.client
import os
import shutil
import socket
import sys
import time
import urllib.request
import zipfile
from pathlib import Path, PurePosixPath, PureWindowsPath
from typing import Final
from tools.repo_paths import REPOSITORY_ROOT

REPO_ROOT: Final[Path] = REPOSITORY_ROOT
GODOT_VERSION: Final[str] = "4.7.2-stable"
TEMPLATE_VERSION: Final[str] = "4.7.2.stable.mono"
RELEASE_URL: Final[str] = f"https://github.com/godotengine/godot/releases/download/{GODOT_VERSION}"
EDITOR_FILE: Final[str] = f"Godot_v{GODOT_VERSION}_mono_win64.zip"
TEMPLATES_FILE: Final[str] = f"Godot_v{GODOT_VERSION}_mono_export_templates.tpz"
# Copied by hand from SHA512-SUMS.txt of the 4.7.2-stable release. A sums file that the workflow downloads is never trusted.
PINNED_SHA512: Final[dict[str, str]] = {
    EDITOR_FILE: "79229fd112b0c9cbeab82363a4ef7be18ea70f1caf86bf912789335b136fbe7e01db0053a33461438c5da1c680c17bbb10040bd09bedc51221cd4423d0367757",
    TEMPLATES_FILE: "bb5c41d72370ed743660361f6228006f808ab04ca33abdc545d740b044f3fe057f32ae8cb7873a1bc86ddcd82ae683b9f6dfdfe4179852f2c0f1acde2ff6bd5a",
}
SELF_CONTAINED_MARKER: Final[str] = "_sc_"
TEMPLATES_ARCHIVE_FOLDER: Final[str] = "templates/"
DOWNLOAD_ATTEMPTS: Final[int] = 3
SOCKET_TIMEOUT_SECONDS: Final[int] = 60
DOWNLOAD_FOLDER: Final[str] = "_downloads"


def download(url: str, path: Path) -> None:
    """
    Why this exists:
        The one place that touches the network, so that tests replace it.
    When to use:
        For each of the two files.
    What to expect:
        The file at ``path``. A failed attempt, including a connection that closes early, is retried up to three
        times with a growing pause, and each retry starts the file again from nothing. The last failure is raised.
    """
    for attempt in range(1, DOWNLOAD_ATTEMPTS + 1):
        try:
            socket.setdefaulttimeout(SOCKET_TIMEOUT_SECONDS)
            with urllib.request.urlopen(url, timeout=SOCKET_TIMEOUT_SECONDS) as response, path.open("wb") as stream:  # noqa: S310
                shutil.copyfileobj(response, stream, length=1 << 20)
            return
        except (OSError, http.client.HTTPException):
            path.unlink(missing_ok=True)
            if attempt == DOWNLOAD_ATTEMPTS:
                raise
            time.sleep(5 * attempt)


def verify_sha512(path: Path, expected: str) -> str | None:
    """
    Why this exists:
        Refuse a download that differs from the pinned sum.
    When to use:
        After each download, before anything is unpacked.
    What to expect:
        None when the file's SHA-512 equals ``expected``, otherwise a message that does not hold the sums.
    """
    digest = hashlib.sha512()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1 << 20), b""):
            digest.update(block)
    if digest.hexdigest() != expected.lower():
        return f"{path.name} does not match its pinned SHA-512 sum."
    return None


def _is_unsafe(name: str) -> bool:
    """True for a member name that is absolute, holds a drive or climbs out of its folder."""
    windows = PureWindowsPath(name)
    posix = PurePosixPath(name)
    return (
        posix.is_absolute()
        or windows.is_absolute()
        or bool(windows.drive)
        or name.startswith(("/", "\\"))
        or ".." in windows.parts
        or ".." in posix.parts
    )


def safe_extract(zip_path: Path, dest: Path, only_below: str = "") -> None:
    """
    Why this exists:
        Unpack a zip without letting a member write outside ``dest``.
    When to use:
        For both archives.
    What to expect:
        Every member, or with ``only_below`` the members below that folder, with that folder's name removed.
        ``ValueError`` for an unsafe member name, before anything is written.
    """
    with zipfile.ZipFile(zip_path) as archive:
        names = archive.namelist()
        for name in names:
            if _is_unsafe(name):
                raise ValueError(f"{zip_path.name} holds a member with an unsafe path.")
        dest.mkdir(parents=True, exist_ok=True)
        for name in names:
            if only_below and not name.startswith(only_below):
                continue
            relative = name[len(only_below) :]
            if not relative:
                continue
            target = dest / relative
            if name.endswith("/"):
                target.mkdir(parents=True, exist_ok=True)
                continue
            target.parent.mkdir(parents=True, exist_ok=True)
            with archive.open(name) as source, target.open("wb") as stream:
                shutil.copyfileobj(source, stream, length=1 << 20)


def find_console_program(extracted: Path) -> Path:
    """
    Why this exists:
        Find the console program that returns Godot's output, wherever the archive's top folder puts it.
    When to use:
        After the editor is unpacked.
    What to expect:
        The one ``*_console.exe`` below ``extracted``. ``ValueError`` for none or several.
    """
    found = sorted(extracted.rglob("*_console.exe"))
    if len(found) != 1:
        raise ValueError(f"Expected one console program under the editor folder and found {len(found)}.")
    return found[0]


def install_templates(templates: Path, godot_dir: Path) -> Path:
    """
    Why this exists:
        Put the export templates where a self-contained editor looks, without touching the user's application data.
    When to use:
        After the editor is unpacked. ``godot_dir`` is the folder that holds the editor programs.
    What to expect:
        An empty ``_sc_`` file beside the programs, the templates under
        ``editor_data/export_templates/4.7.2.stable.mono`` and that folder returned. ``ValueError`` when its
        ``version.txt`` does not read ``4.7.2.stable.mono``.
    """
    target = godot_dir / "editor_data" / "export_templates" / TEMPLATE_VERSION
    safe_extract(templates, target, only_below=TEMPLATES_ARCHIVE_FOLDER)
    version_file = target / "version.txt"
    if not version_file.is_file() or version_file.read_text(encoding="utf-8").strip() != TEMPLATE_VERSION:
        raise ValueError(f"The export templates' version.txt does not read {TEMPLATE_VERSION}.")
    (godot_dir / SELF_CONTAINED_MARKER).write_bytes(b"")
    return target


def check_destination(dest: Path, repo_root: Path = REPO_ROOT) -> str | None:
    """
    Why this exists:
        Keep a download of 1 GiB out of the repository and out of a folder that already holds something.
    When to use:
        Before downloading.
    What to expect:
        None when ``dest`` is outside the repository and is missing or empty, otherwise a refusal message.
    """
    resolved = dest.resolve()
    root = repo_root.resolve()
    if resolved == root or root in resolved.parents:
        return "--dest must be outside the repository."
    if resolved.exists() and (not resolved.is_dir() or any(resolved.iterdir())):
        return "--dest must be empty or not exist yet."
    return None


def append_github_env(godot_path: Path, github_env: Path) -> None:
    """Add ``GODOT_PATH=<path>`` to the file that ``GITHUB_ENV`` names, so that later steps see it."""
    with github_env.open("a", encoding="utf-8", newline="\n") as stream:
        stream.write(f"GODOT_PATH={godot_path}\n")


def fetch_and_install(dest: Path) -> Path:
    """
    Why this exists:
        The whole job, apart from the command line.
    When to use:
        From ``main`` and from tests that replace ``download``.
    What to expect:
        The path of the console program. ``ValueError`` when a sum does not match, an archive is unsafe or the
        templates are not for this version. The downloaded archives are removed.
    """
    dest.mkdir(parents=True, exist_ok=True)
    downloads = dest / DOWNLOAD_FOLDER
    downloads.mkdir()
    for name in (EDITOR_FILE, TEMPLATES_FILE):
        download(f"{RELEASE_URL}/{name}", downloads / name)
        problem = verify_sha512(downloads / name, PINNED_SHA512[name])
        if problem:
            raise ValueError(problem)
    editor = dest / "editor"
    safe_extract(downloads / EDITOR_FILE, editor)
    console = find_console_program(editor)
    install_templates(downloads / TEMPLATES_FILE, console.parent)
    shutil.rmtree(downloads)
    return console


def main(argv: list[str] | None = None) -> int:
    """Download and install Godot. Exit codes: 0 done, 1 failed, 2 refused destination."""
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")  # type: ignore[attr-defined]
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dest", type=Path, required=True)
    parser.add_argument("--github-env", action="store_true", help="Append GODOT_PATH to the file that GITHUB_ENV names.")
    options = parser.parse_args(argv)
    refusal = check_destination(options.dest)
    if refusal:
        print(refusal)
        return 2
    github_env = os.environ.get("GITHUB_ENV")
    if options.github_env and not github_env:
        print("--github-env needs the GITHUB_ENV environment variable.")
        return 2
    try:
        console = fetch_and_install(options.dest.resolve())
    except (OSError, ValueError, zipfile.BadZipFile, http.client.HTTPException) as error:
        print(f"Godot could not be installed: {error}")
        return 1
    if options.github_env and github_env:
        append_github_env(console, Path(github_env))
    print(console)
    return 0


if __name__ == "__main__":
    sys.exit(main())
