"""Sums of model calls and their four kinds of tokens."""

from __future__ import annotations

from dataclasses import dataclass

TOKEN_FIELDS = ("input_tokens", "output_tokens", "cache_creation_input_tokens", "cache_read_input_tokens")
"""The four top-level usage integers. The nested ``cache_creation`` and ``iterations`` objects repeat them and are never added."""

SYNTHETIC_MODEL = "<synthetic>"
"""The model name of calls that Claude Code makes itself, which carry no tokens."""


@dataclass
class Usage:
    """Purpose: Counts calls and the four kinds of tokens. When to use: One for each branch and model. Expected outcome: ``total`` adds the four kinds."""

    calls: int = 0
    input_tokens: int = 0
    output_tokens: int = 0
    cache_write_tokens: int = 0
    cache_read_tokens: int = 0

    @property
    def total(self) -> int:
        """Input, output, cache writes and cache reads together."""
        return self.input_tokens + self.output_tokens + self.cache_write_tokens + self.cache_read_tokens

    def add_call(self, tokens: tuple[int, int, int, int]) -> None:
        """Adds one call with its input, output, cache write and cache read tokens."""
        self.calls += 1
        self.input_tokens += tokens[0]
        self.output_tokens += tokens[1]
        self.cache_write_tokens += tokens[2]
        self.cache_read_tokens += tokens[3]

    def add(self, other: "Usage") -> None:
        """Adds another sum into this one."""
        self.calls += other.calls
        self.input_tokens += other.input_tokens
        self.output_tokens += other.output_tokens
        self.cache_write_tokens += other.cache_write_tokens
        self.cache_read_tokens += other.cache_read_tokens


def read_tokens(usage: dict) -> tuple[int, int, int, int]:
    """Reads the four top-level integers of a usage object, treating anything else as zero."""
    values = []
    for name in TOKEN_FIELDS:
        value = usage.get(name)
        values.append(value if isinstance(value, int) and not isinstance(value, bool) else 0)
    return values[0], values[1], values[2], values[3]
