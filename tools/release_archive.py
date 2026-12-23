"""Write the archives that players download, one kind for each platform.

``tools.release_package`` calls it. It uses only the standard library. The archives hold no build-machine name:
a tar has no user or group names and a fixed time, and no archive stores a path of the machine that wrote it.
"""

from __future__ import annotations

import fnmatch
import gzip
import shutil
import tarfile
import zipfile
from pathlib import Path
from typing import Final

from tools.export_platforms import ExportPlatform

FILE_MODE: Final[int] = 0o644
EXECUTABLE_MODE: Final[int] = 0o755
TAR_SUFFIX: Final[str] = ".tar.gz"
ZIP_SUFFIX: Final[str] = ".zip"
COMPRESSION_LEVEL: Final[int] = 6
COPY_CHUNK_BYTES: Final[int] = 1024 * 1024


def relative_files(folder: Path) -> list[str]:
    """Every file under the folder, relative, with forward slashes, in ordinal order."""
    return sorted(path.relative_to(folder).as_posix() for path in folder.rglob("*") if path.is_file())


def top_folder_name(archive_path: Path) -> str:
    """
    Why this exists:
        The top folder of an archive is named like the archive, whatever its extension is.
    When to use:
        By every writer, and by the checks that strip the top folder.
    What to expect:
        The file name without ``.tar.gz`` or ``.zip``.
    """
    name = archive_path.name
    for suffix in (TAR_SUFFIX, ZIP_SUFFIX):
        if name.endswith(suffix):
            return name[: -len(suffix)]
    return archive_path.stem


def write_zip(folder: Path, zip_path: Path) -> None:
    """
    Why this exists:
        Make the one file that Windows players download.
    When to use:
        After the package problems check returns nothing.
    What to expect:
        Every file under ``folder`` in the zip, below a top folder named like the zip, deflated, in ordinal
        order, with forward slashes.
    """
    top = top_folder_name(zip_path)
    with zipfile.ZipFile(zip_path, "w", zipfile.ZIP_DEFLATED, compresslevel=COMPRESSION_LEVEL) as archive:
        for name in relative_files(folder):
            archive.write(folder / name, f"{top}/{name}")


def _tar_mode(relative: str, platform: ExportPlatform) -> int:
    """The Unix mode of a file in the tar: executable when the platform's table says so."""
    if any(fnmatch.fnmatchcase(relative, pattern) for pattern in platform.executables):
        return EXECUTABLE_MODE
    return FILE_MODE


def write_tar_gz(folder: Path, tar_path: Path, platform: ExportPlatform) -> None:
    """
    Why this exists:
        A Linux player must be able to start the program and the host without ``chmod``, and an export made on
        Windows has no Unix modes, so the modes come from the platform's table and not from the disk.
    When to use:
        After the package problems check returns nothing, for a platform whose archive is a tar.
    What to expect:
        The top folder, every folder (mode 0755) and every file below it, in ordinal order. A file whose path
        matches one of the platform's ``executables`` patterns gets 0755 and any other 0644. User and group are 0 with
        empty names, and every time is the newest file's, so two runs over the same files write the same bytes.
    """
    top = top_folder_name(tar_path)
    files = relative_files(folder)
    folders = sorted({parent.as_posix() for name in files for parent in Path(name).parents if parent.as_posix() != "."})
    stamp = int(max((folder / name).stat().st_mtime for name in files)) if files else 0
    entries = sorted([*((name, False) for name in files), *((name, True) for name in folders)])
    with tar_path.open("wb") as stream:
        with gzip.GzipFile(filename="", mode="wb", fileobj=stream, compresslevel=COMPRESSION_LEVEL, mtime=stamp) as compressed:
            with tarfile.open(fileobj=compressed, mode="w", format=tarfile.GNU_FORMAT) as archive:
                for name, is_folder in [("", True), *entries]:
                    info = tarfile.TarInfo(f"{top}/{name}".rstrip("/"))
                    info.mtime, info.uid, info.gid, info.uname, info.gname = stamp, 0, 0, "", ""
                    if is_folder:
                        info.type, info.mode = tarfile.DIRTYPE, EXECUTABLE_MODE
                        archive.addfile(info)
                        continue
                    source = folder / name
                    info.size, info.mode = source.stat().st_size, _tar_mode(name, platform)
                    with source.open("rb") as content:
                        archive.addfile(info, content)


def write_macos_zip(folder: Path, godot_zip_name: str, zip_path: Path) -> None:
    """
    Why this exists:
        Godot's macOS export is a zip with the app's Unix modes and links, which unpacking on Windows would lose, so
        the app's entries are copied from it with their own attributes and never written to disk.
    When to use:
        After the package problems check returns nothing, for the macOS download.
    What to expect:
        Godot's entries first, below the top folder, with their modes, then every other file of ``folder`` except
        Godot's own zip, deflated and in ordinal order. ``FileNotFoundError`` when Godot's zip is missing.
    """
    top = top_folder_name(zip_path)
    with zipfile.ZipFile(folder / godot_zip_name) as source, zipfile.ZipFile(
        zip_path, "w", zipfile.ZIP_DEFLATED, compresslevel=COMPRESSION_LEVEL
    ) as archive:
        for entry in source.infolist():
            copy = zipfile.ZipInfo(f"{top}/{entry.filename}", entry.date_time)
            copy.external_attr, copy.create_system = entry.external_attr, entry.create_system
            copy.compress_type = zipfile.ZIP_STORED if entry.is_dir() else zipfile.ZIP_DEFLATED
            copy.file_size = entry.file_size
            if entry.is_dir():
                archive.writestr(copy, b"")
                continue
            with source.open(entry) as content, archive.open(copy, "w", force_zip64=entry.file_size > 2**30) as written:
                shutil.copyfileobj(content, written, COPY_CHUNK_BYTES)
        for name in relative_files(folder):
            if name != godot_zip_name:
                archive.write(folder / name, f"{top}/{name}")


def archive_names(archive_path: Path) -> list[str]:
    """
    Why this exists:
        Let the checks and the tests read what an archive holds without unpacking it.
    When to use:
        After an archive is written.
    What to expect:
        The names of the files, relative to the top folder, in the archive's own order. Folders are left out.
    """
    top = top_folder_name(archive_path)
    prefix = f"{top}/"
    if archive_path.name.endswith(TAR_SUFFIX):
        with tarfile.open(archive_path, "r:gz") as archive:
            names = [member.name for member in archive.getmembers() if member.isfile()]
    else:
        with zipfile.ZipFile(archive_path) as archive:
            names = [name for name in archive.namelist() if not name.endswith("/")]
    return [name.removeprefix(prefix) for name in names]
