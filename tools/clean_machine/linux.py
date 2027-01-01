"""The Linux clean-machine check: a download in a plain Ubuntu container that installs only what the README lists."""

from __future__ import annotations

import secrets
import shutil
import subprocess
import threading
import time
from pathlib import Path
from typing import Final

from tools.clean_machine.common import (
    ALLOWED_CLIENT_LINES,
    FAILED_PREFIX,
    LINUX_PACKAGES,
    LINUX_PICTURE_PACKAGES,
    MATCH_TIME_LIMIT_SECONDS,
    PASSED_LINE,
    new_scratch_folder,
    scrubbed_environment,
    settings_text,
)
from tools.check_scene import ERROR_PREFIXES, READY_LINE
from tools.export_platforms import LINUX
from tools.release_archive import write_tar_gz

IMAGE: Final[str] = "ubuntu:24.04"
DEFAULT_NAME_PREFIX: Final[str] = "aw-clean-"
SCRIPT_PATH: Final[Path] = Path(__file__).resolve().parent / "linux_check.sh"
CONTAINER_SCRIPT: Final[str] = "/check/linux_check.sh"
CONTAINER_DOWNLOAD_FOLDER: Final[str] = "/download"
# The whole run: installing packages, the client, a two-turn match and the host's goodbye.
RUN_TIME_LIMIT_SECONDS: Final[int] = MATCH_TIME_LIMIT_SECONDS + 1800


def container_name(prefix: str) -> str:
    """The name of this run's container: the prefix and eight random hexadecimal characters."""
    return f"{prefix}{secrets.token_hex(4)}"


def bind_mount(source: Path, target: str) -> list[str]:
    """
    Why this exists:
        ``-v`` splits on colons, which a Windows drive letter holds, so a read-only bind mount is written with ``--mount``.
    When to use:
        For every file that the container reads from this machine.
    What to expect:
        The two docker arguments of a read-only bind mount. Each is one list item, so no shell ever sees them.
    """
    return ["--mount", f"type=bind,source={source},target={target},readonly"]


def script_arguments(archive_target: str, picture: bool) -> list[str]:
    """
    Why this exists:
        Hand the script every value that it needs, so that it holds no copy of them.
    When to use:
        When the docker command is built.
    What to expect:
        The script's arguments in the order that its header lists.
    """
    return [
        " ".join(LINUX_PACKAGES),
        " ".join(LINUX_PICTURE_PACKAGES),
        archive_target,
        READY_LINE,
        "|".join(ERROR_PREFIXES),
        settings_text(),
        "picture" if picture else "no-picture",
        *ALLOWED_CLIENT_LINES,
    ]


def docker_run_command(name: str, archive: Path, picture: bool) -> list[str]:
    """
    Why this exists:
        One place writes the docker command, so that a test can read it.
    When to use:
        By ``run_linux_check``.
    What to expect:
        ``docker run --rm`` with the container's name, the archive and the script mounted read-only, and no
        environment variable passed in, so no key can reach the container.
    """
    archive_target = f"{CONTAINER_DOWNLOAD_FOLDER}/{archive.name}"
    return [
        "docker",
        "run",
        "--rm",
        "--name",
        name,
        *bind_mount(archive, archive_target),
        *bind_mount(SCRIPT_PATH, CONTAINER_SCRIPT),
        IMAGE,
        "sh",
        CONTAINER_SCRIPT,
        *script_arguments(archive_target, picture),
    ]


def docker_answers(environment: dict[str, str]) -> bool:
    """True when ``docker version`` reaches a running Docker engine."""
    try:
        result = subprocess.run(
            ["docker", "version", "--format", "{{.Server.Version}}"],
            capture_output=True,
            text=True,
            check=False,
            timeout=60,
            env=environment,
        )
    except (OSError, subprocess.TimeoutExpired):
        return False
    return result.returncode == 0 and bool(result.stdout.strip())


def image_present(environment: dict[str, str]) -> bool:
    """True when the Ubuntu image is already on this machine."""
    result = subprocess.run(["docker", "image", "inspect", IMAGE], capture_output=True, check=False, env=environment)
    return result.returncode == 0


def run_streaming(command: list[str], environment: dict[str, str], time_limit: int) -> tuple[str, int]:
    """
    Why this exists:
        Show the container's output as it comes and still keep it, with a limit that only catches a hang.
    When to use:
        For the one long docker command.
    What to expect:
        The text and the exit code, -1 when the limit passes (the process is killed).
    """
    process = subprocess.Popen(
        command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8", errors="replace", env=environment
    )
    lines: list[str] = []

    def read() -> None:
        assert process.stdout is not None
        for line in process.stdout:
            lines.append(line)
            print(line, end="")

    reader = threading.Thread(target=read, daemon=True)
    reader.start()
    started = time.monotonic()
    code: int | None = None
    while code is None:
        try:
            code = process.wait(timeout=1)
        except subprocess.TimeoutExpired:
            if time.monotonic() - started > time_limit:
                process.kill()
                process.wait()
                code = -1
    reader.join(timeout=30)
    return "".join(lines), code


def prepare_archive(download: Path, scratch: Path) -> Path:
    """
    Why this exists:
        A developer may point the check at an export folder, which has no archive yet. It is written with the
        release's own tar writer, so the modes come from the same code.
    When to use:
        Before the docker command.
    What to expect:
        The path of a ``.tar.gz``: the download itself when it is one, or a new one in ``scratch``.
    """
    if download.is_dir():
        archive = scratch / "AgentWars-clean-linux-x86_64.tar.gz"
        write_tar_gz(download, archive, LINUX)
        return archive
    if not download.name.endswith(".tar.gz"):
        raise ValueError("The Linux check needs a .tar.gz archive or an export folder.")
    return download


def run_linux_check(download: Path, name_prefix: str = DEFAULT_NAME_PREFIX, keep_image: bool = False, picture: bool = False) -> int:
    """
    Why this exists:
        Prove that a Linux download starts and plays a short match on a machine that holds only Ubuntu and the listed packages.
    When to use:
        By the command line, after a package or an export.
    What to expect:
        0 when the container printed ``CLEAN CHECK PASSED``, otherwise 1. Docker not running is one sentence and 1,
        and the check did not run. The container is removed in every case, and the image only when this run pulled it.
    """
    scratch = new_scratch_folder()
    environment = scrubbed_environment(scratch, hide_dotnet=False)
    name = container_name(name_prefix)
    pulled = False
    try:
        if not docker_answers(environment):
            print("Docker is not running, so the Linux check did not run.")
            return 1
        archive = prepare_archive(download.resolve(), scratch)
        if not image_present(environment):
            print(f"Pulling {IMAGE}.")
            if subprocess.run(["docker", "pull", IMAGE], check=False, env=environment).returncode != 0:
                print(f"{IMAGE} could not be pulled, so the Linux check did not run.")
                return 1
            pulled = True
        text, code = run_streaming(docker_run_command(name, archive.resolve(), picture), environment, RUN_TIME_LIMIT_SECONDS)
        if code == 0 and PASSED_LINE in text:
            print(PASSED_LINE)
            return 0
        reason = "the container ran out of time" if code == -1 else f"the container exited with code {code}"
        if FAILED_PREFIX not in text:
            print(f"{FAILED_PREFIX}: {reason}")
        return 1
    finally:
        subprocess.run(["docker", "rm", "-f", name], capture_output=True, check=False, env=environment)
        if pulled and not keep_image:
            subprocess.run(["docker", "rmi", IMAGE], capture_output=True, check=False, env=environment)
        shutil.rmtree(scratch, ignore_errors=True)
