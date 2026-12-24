"""The one error type of the effort numbers tool."""

from __future__ import annotations


class EffortError(Exception):
    """A problem with the input that the tool names without a path or any text from a transcript."""
