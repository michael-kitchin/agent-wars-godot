"""Throwaway git repositories for the history scan's tests.

Every secret and personal value that a test plants is made up for testing and is joined from parts at run time, so that
no file of this repository matches a kind of the scan. The caller's own git settings, hooks and ``GIT_*`` variables
never reach a fixture, and nothing here touches the real repository.
"""

from __future__ import annotations

import os
import shutil
import subprocess
import tempfile
from pathlib import Path

GIT_AVAILABLE = shutil.which("git") is not None

# A made-up secret for each content kind, joined from parts. None of them is a real key.
FAKE_CONTENT = {
    "openrouter-key": "sk" + "-or-v1-" + "0" * 64,
    "anthropic-key": "sk" + "-ant-" + "a" * 30,
    "openai-key": "sk" + "-" + "b" * 30,
    "github-token": "ghp" + "_" + "c" * 36,
    "aws-access-key": "AK" + "IA" + "D" * 16,
    "google-api-key": "AI" + "za" + "e" * 35,
    "slack-token": "xo" + "xb-" + "1234567890-abcdef",
    "private-key": "-----BEGIN " + "RSA PRIVATE " + "KEY-----",
    "azure-account-key": "Account" + "Key=" + "f" * 30,
    "home-folder-path": "C:" + "\\" + "Us" + "ers" + "\\" + "Zed" + "\\" + "work",
}
# A made-up person for the personal patterns.
PERSONAL_LITERAL = "Zebu" + "lon Qu" + "ux"
PERSONAL_REGEX_TEXT = "quux-" + "id-" + "4242"
PERSONAL_REGEX_LINE = "re:" + "quux-id-[0-9]+"


def fixture_environment(config_file: Path) -> dict[str, str]:
    """The environment of a fixture: no ``GIT_*`` from the caller, no global or system config, a fixed identity."""
    environment = {name: value for name, value in os.environ.items() if not name.upper().startswith("GIT_")}
    environment.update(
        {
            "GIT_CONFIG_GLOBAL": str(config_file),
            "GIT_CONFIG_NOSYSTEM": "1",
            "GIT_CONFIG_COUNT": "2",
            "GIT_CONFIG_KEY_0": "user.name",
            "GIT_CONFIG_VALUE_0": "test",
            "GIT_CONFIG_KEY_1": "user.email",
            "GIT_CONFIG_VALUE_1": "test@example.invalid",
        }
    )
    return environment


class FixtureRepo:
    """A temporary repository. Use it as a context manager or call ``close``."""

    def __init__(self) -> None:
        self.holder = tempfile.TemporaryDirectory()
        base = Path(self.holder.name)
        self.config_file = base / "empty.gitconfig"
        self.config_file.write_text("", encoding="utf-8")
        self.root = base / "repo"
        self.root.mkdir()
        self.git("init", "-q", "-b", "main")

    def close(self) -> None:
        """Remove the repository. ``TemporaryDirectory`` also removes git's read-only files on Windows."""
        self.holder.cleanup()

    def git(
        self, *arguments: str, data: bytes | None = None, extra_environment: dict[str, str] | None = None
    ) -> str:
        """Run git in the repository and return its standard output. A failure raises with git's own error text."""
        environment = fixture_environment(self.config_file)
        environment.update(extra_environment or {})
        result = subprocess.run(
            ["git", *arguments], cwd=self.root, input=data, capture_output=True, env=environment, check=False
        )
        if result.returncode != 0:
            raise RuntimeError(f"git {arguments[0]} failed: {result.stderr.decode('utf-8', errors='replace')}")
        return result.stdout.decode("utf-8", errors="replace").strip()

    def commit(
        self, files: dict[str, bytes | str | None], message: str = "change", extra_environment: dict[str, str] | None = None
    ) -> str:
        """Write the files (``None`` deletes one), commit everything and return the commit id."""
        for name, content in files.items():
            path = self.root / name
            if content is None:
                path.unlink()
                continue
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(content if isinstance(content, bytes) else content.encode("utf-8"))
        self.git("add", "-A")
        self.git("commit", "-q", "--allow-empty", "-m", message, extra_environment=extra_environment)
        return self.git("rev-parse", "HEAD")
