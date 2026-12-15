"""The kinds of finding that the history scan looks for.

Why this exists: One place lists what must not become public, so that the scan, its tests and its allowlist share names.
When to use: Import ``PATH_KINDS``, ``CONTENT_KINDS`` and ``load_personal_kinds`` from the scan.
What to expect: Compiled patterns. No pattern here may match this file's own source, so literal prefixes are written
in two pieces and the test of the scan applies every kind to the scan's own files to prove it.
"""

from __future__ import annotations

import re
from dataclasses import dataclass
from pathlib import Path
from typing import Final

PERSONAL_KIND: Final[str] = "personal"
UNATTRIBUTED_KIND: Final[str] = "unattributed"
REGEX_PREFIX: Final[str] = "re:"


@dataclass(frozen=True)
class PathKind:
    """A kind of finding that a file's path alone gives away."""

    name: str
    pattern: re.Pattern[str]
    description: str


@dataclass(frozen=True)
class ContentKind:
    """A kind of finding that the text of a file or a commit message gives away."""

    name: str
    pattern: re.Pattern[bytes]
    description: str


class PersonalPatternError(ValueError):
    """A line of the personal patterns file is not a valid pattern. It carries the line number and never the line."""

    def __init__(self, line_number: int) -> None:
        super().__init__(f"Line {line_number} of the personal patterns file is not a valid pattern.")
        self.line_number = line_number


def _path(name: str, pattern: str, description: str) -> PathKind:
    return PathKind(name, re.compile(pattern, re.IGNORECASE), description)


def _content(name: str, pattern: bytes, description: str) -> ContentKind:
    return ContentKind(name, re.compile(pattern), description)


PATH_KINDS: Final[tuple[PathKind, ...]] = (
    _path("recording", r"\.agentwars$", "A recorded match, which is a person's own data"),
    _path("match-database", r"\.(sqlite3?|db)$", "A saved match database"),
    _path(
        "credential-file",
        r"(^|/)([^/]*\.(pfx|p12|pem|key|keystore)|id_rsa[^/]*|\.env(\.(?!example$)[^/]*)?|credentials\.json)$",
        "A key, certificate or credentials file",
    ),
    _path(
        "local-settings",
        r"(^|/)(\.claude/settings\.local\.json|appsettings[^/]*\.local\.json)$",
        "A settings file that belongs to one machine",
    ),
    _path("saved-model-key", r"(^|/)commander-key\.bin$", "A model key that the client saved"),
)

# Names that stand for any user in a documentation example, and so are not a person's home folder.
_GENERIC_NAMES: Final[bytes] = b"(?!(?:Public|Default|runner|vsts|user|username|you|name|me|example|<)(?:[\\\\/\\s]|$))"
_HOME_NAME: Final[bytes] = b"[^\\\\/\\s\"'<>$%{}*:]+"

CONTENT_KINDS: Final[tuple[ContentKind, ...]] = (
    _content("openrouter-key", b"sk" b"-or-v1-[0-9a-fA-F]{32,}", "An OpenRouter key"),
    _content("anthropic-key", b"sk" b"-ant-[A-Za-z0-9_-]{20,}", "An Anthropic key"),
    _content(
        "openai-key",
        b"(?<![A-Za-z0-9])sk" b"-(?!or-v1-|ant-)[A-Za-z0-9_-]{20,}",
        "An OpenAI style key",
    ),
    _content(
        "github-token",
        b"(?:gh[pousr]" b"_[A-Za-z0-9]{36,}|github" b"_pat_[A-Za-z0-9_]{22,})",
        "A GitHub token",
    ),
    _content("aws-access-key", b"(?<![A-Z0-9])AK" b"IA[0-9A-Z]{16}(?![A-Z0-9])", "An AWS access key ID"),
    _content("google-api-key", b"AI" b"za[0-9A-Za-z_-]{35}", "A Google API key"),
    _content("slack-token", b"xo" b"x[abprs]-[0-9A-Za-z-]{10,}", "A Slack token"),
    _content("private-key", b"-----BEGIN [A-Z ]*PRIVATE" b" KEY-----", "A private key block"),
    _content("azure-account-key", b"Account" b"Key=[A-Za-z0-9+/=]{20,}", "An Azure storage account key"),
    _content(
        "home-folder-path",
        b"(?:[A-Za-z]:[\\\\/]Us" b"ers[\\\\/]|/ho" b"me/|/Us" b"ers/)" + _GENERIC_NAMES + _HOME_NAME,
        "A path into a person's home folder, which names the person",
    ),
)

ALL_KIND_NAMES: Final[tuple[str, ...]] = (
    *(kind.name for kind in PATH_KINDS),
    *(kind.name for kind in CONTENT_KINDS),
    PERSONAL_KIND,
    UNATTRIBUTED_KIND,
)


def parse_personal_lines(text: str) -> list[tuple[int, str]]:
    """
    Why this exists:
        Read the owner's private list of what must stay private.
    When to use:
        On the text of the personal patterns file.
    What to expect:
        ``(line number, line)`` for each line that is not blank and does not start with ``#``.
    """
    return [
        (number, line.strip())
        for number, line in enumerate(text.splitlines(), start=1)
        if line.strip() and not line.lstrip().startswith("#")
    ]


def load_personal_kinds(file: Path | None) -> list[ContentKind]:
    """
    Why this exists:
        Turn the personal patterns file into patterns. Plain lines match as case-insensitive literals, and lines
        that start with ``re:`` as case-insensitive regular expressions.
    When to use:
        Once, before a scan.
    What to expect:
        One ``personal`` kind for each line, or an empty list for no file. ``PersonalPatternError`` names the
        line number of a bad pattern and never its text. The file is UTF-8, with or without the byte order mark
        that Windows editors and PowerShell write, so that its first pattern is not silently lost.
        ``UnicodeDecodeError`` for any other encoding, such as UTF-16, whose patterns would otherwise match nothing.
    """
    if file is None:
        return []
    kinds: list[ContentKind] = []
    for number, line in parse_personal_lines(file.read_bytes().decode("utf-8-sig")):
        try:
            if line.startswith(REGEX_PREFIX):
                body = line[len(REGEX_PREFIX) :].strip().encode("utf-8")
                if not body:
                    raise PersonalPatternError(number)
                pattern = re.compile(body, re.IGNORECASE)
                if pattern.search(b""):
                    raise PersonalPatternError(number)
            else:
                pattern = re.compile(re.escape(line.encode("utf-8")), re.IGNORECASE)
        except re.error:
            raise PersonalPatternError(number) from None
        kinds.append(ContentKind(PERSONAL_KIND, pattern, "Text from the owner's personal patterns file"))
    return kinds
