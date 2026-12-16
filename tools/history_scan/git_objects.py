"""Everything of the history scan that calls git.

Why this exists: The scan reads commits, paths, blobs and commit messages, and nothing else. One module runs git, with
a fixed environment, so that no setting of the caller can aim it at another repository or change what it prints.
When to use: Import the functions from the scan.
What to expect: Plain data. A failed git command raises ``RuntimeError`` that names the command and never its output.
Author and committer names and addresses are never read.
"""

from __future__ import annotations

import os
import subprocess
from dataclasses import dataclass, field
from pathlib import Path
from typing import Final, Iterator

ALL_REFS: Final[tuple[str, ...]] = ("--exclude=refs/stash", "--all")
EMPTY_ID: Final[str] = "0" * 40
BLOB_MODES: Final[frozenset[str]] = frozenset({"100644", "100755", "120000"})
READ_BATCH_BYTES: Final[int] = 64 * 1024 * 1024


@dataclass
class History:
    """What the log shows: the commits in order, the first commit of each path and of each blob."""

    commits: list[str] = field(default_factory=list)
    # path -> (first commit, id of the blob or object first stored there)
    paths: dict[str, tuple[str, str]] = field(default_factory=dict)
    # blob id -> (first commit, first path)
    blobs: dict[str, tuple[str, str]] = field(default_factory=dict)


def clean_environment() -> dict[str, str]:
    """The caller's environment without any ``GIT_*`` variable, so that a hook's ``GIT_DIR`` cannot redirect git."""
    return {name: value for name, value in os.environ.items() if not name.upper().startswith("GIT_")}


def run_git(repo: Path, arguments: list[str], data: bytes | None = None) -> bytes:
    """
    Why this exists:
        The one place where git runs.
    When to use:
        For every git call of the scan.
    What to expect:
        The standard output. ``RuntimeError`` naming the git subcommand when git exits with a non-zero code.
    """
    command = ["git", "-c", "core.quotePath=false", *arguments]
    result = subprocess.run(
        command, cwd=repo, input=data, capture_output=True, check=False, env=clean_environment()
    )
    if result.returncode != 0:
        subcommand = next((argument for argument in arguments if not argument.startswith("-")), "git")
        raise RuntimeError(f"git {subcommand} failed with exit code {result.returncode}.")
    return result.stdout


def _decode(raw: bytes) -> str:
    return raw.decode("utf-8", errors="replace")


def list_history(repo: Path) -> History:
    """
    Why this exists:
        Find, for every path and every blob, the first commit that held it.
    When to use:
        Once per scan.
    What to expect:
        Commits oldest first. A deleted blob is still listed with the commit that added it. The stash is left out.
    """
    output = run_git(
        repo,
        [
            "log", *ALL_REFS, "--topo-order", "--reverse", "--root", "--no-renames", "--raw", "-z",
            "--no-abbrev", "--diff-merges=first-parent", "--format=commit %H",
        ],
    )
    history = History()
    tokens = output.split(b"\0")
    commit = ""
    index = 0
    while index < len(tokens):
        token = tokens[index].lstrip(b"\n")
        index += 1
        if token.startswith(b":"):
            fields = token[1:].split(b" ")
            path = _decode(tokens[index]) if index < len(tokens) else ""
            index += 1
            if len(fields) < 5 or not commit:
                continue
            mode, new_id, status = _decode(fields[1]), _decode(fields[3]), _decode(fields[4])
            if status.startswith("D") or new_id == EMPTY_ID:
                continue
            history.paths.setdefault(path, (commit, new_id))
            if mode in BLOB_MODES:
                history.blobs.setdefault(new_id, (commit, path))
        elif token.strip().startswith(b"commit "):
            commit = _decode(token.strip()[len(b"commit ") :])
            history.commits.append(commit)
    return history


def all_blobs(repo: Path) -> dict[str, int]:
    """
    Why this exists:
        List every blob that any ref reaches, so that a gap in the log's attribution cannot hide content.
    When to use:
        Once per scan.
    What to expect:
        A map from blob id to its size in bytes.
    """
    listing = run_git(repo, ["rev-list", "--objects", *ALL_REFS])
    ids = [line.split(b" ", 1)[0] for line in listing.split(b"\n") if line]
    return blob_sizes(repo, [_decode(item) for item in ids])


def blob_sizes(repo: Path, ids: list[str]) -> dict[str, int]:
    """The size of each blob among the objects named, read with ``git cat-file --batch-check``."""
    if not ids:
        return {}
    output = run_git(repo, ["cat-file", "--batch-check"], "".join(f"{item}\n" for item in ids).encode("ascii"))
    sizes: dict[str, int] = {}
    for line in output.split(b"\n"):
        parts = line.split(b" ")
        if len(parts) == 3 and parts[1] == b"blob":
            sizes[_decode(parts[0])] = int(parts[2])
    return sizes


def read_blobs(repo: Path, ids: list[tuple[str, int]]) -> Iterator[tuple[str, bytes]]:
    """
    Why this exists:
        Read the text of many blobs without one git process each.
    When to use:
        For blobs that are small enough to read. ``ids`` pairs each blob id with its size.
    What to expect:
        ``(id, content)`` in the order given, read through ``git cat-file --batch`` in groups of limited size.
    """
    group: list[str] = []
    group_bytes = 0
    for blob_id, size in [*ids, ("", 0)]:
        if group and (not blob_id or group_bytes + size > READ_BATCH_BYTES):
            yield from _read_group(repo, group)
            group, group_bytes = [], 0
        if blob_id:
            group.append(blob_id)
            group_bytes += size


def _read_group(repo: Path, group: list[str]) -> Iterator[tuple[str, bytes]]:
    output = run_git(repo, ["cat-file", "--batch"], "".join(f"{item}\n" for item in group).encode("ascii"))
    position = 0
    for blob_id in group:
        newline = output.index(b"\n", position)
        header = output[position:newline].split(b" ")
        if len(header) != 3 or header[1] != b"blob":
            position = newline + 1
            continue
        size = int(header[2])
        start = newline + 1
        yield blob_id, output[start : start + size]
        position = start + size + 1


def commit_messages(repo: Path) -> list[tuple[str, bytes]]:
    """
    Why this exists:
        A key or a name can sit in a commit message as well as in a file.
    When to use:
        Once per scan.
    What to expect:
        ``(commit id, message bytes)`` for every commit that a ref reaches, the stash excluded.
    """
    output = run_git(repo, ["log", *ALL_REFS, "--format=%H%x00%B%x1e"])
    messages: list[tuple[str, bytes]] = []
    for record in output.split(b"\x1e"):
        record = record.lstrip(b"\n")
        if not record:
            continue
        commit_id, _, body = record.partition(b"\0")
        messages.append((_decode(commit_id), body))
    return messages


def tag_messages(repo: Path) -> list[tuple[str, bytes]]:
    """
    Why this exists:
        An annotated tag carries a message of its own, which becomes public when the tag is pushed.
    When to use:
        Once per scan.
    What to expect:
        ``(tag object id, message bytes)`` for every annotated tag. The tagger's name and address are not part of
        ``%(contents)`` and are never read. A lightweight tag has no message of its own and is left out.
    """
    output = run_git(
        repo, ["for-each-ref", "refs/tags", "--format=%(objecttype)%00%(objectname)%00%(contents)%1e"]
    )
    messages: list[tuple[str, bytes]] = []
    for record in output.split(b"\x1e"):
        object_type, _, rest = record.lstrip(b"\n").partition(b"\0")
        if object_type != b"tag":
            continue
        tag_id, _, body = rest.partition(b"\0")
        messages.append((_decode(tag_id), body))
    return messages


def is_tracked(repo: Path, path: Path) -> bool:
    """True when git tracks the file, which the personal patterns file must never be."""
    try:
        relative = path.resolve().relative_to(repo.resolve())
    except ValueError:
        return False
    try:
        run_git(repo, ["ls-files", "--error-unmatch", "--", relative.as_posix()])
    except RuntimeError:
        return False
    return True
