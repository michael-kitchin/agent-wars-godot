"""Counts time between neighboring moments, leaving out the idle gaps.

Purpose: Holds the gap rule of the effort numbers: time between two neighboring moments counts only when the gap is at most ``IDLE_GAP_HOURS``.
When to use: Call it with sorted or unsorted moments in whole milliseconds since 1970 UTC.
Expected outcome: ``counted_ms`` is the time that counts, ``stretches`` are the runs it comes from, and idle time is in neither.
Exceptions: None. Fewer than two moments give no time and no stretch.
"""

from __future__ import annotations

from datetime import datetime, timedelta, timezone
from typing import Final, Iterable

IDLE_GAP_HOURS: Final[int] = 2
"""The longest gap between neighboring moments that counts as work. A longer gap is idle time."""

MS_PER_HOUR: Final[int] = 3_600_000
"""Milliseconds in one hour."""

EPOCH: Final[datetime] = datetime(1970, 1, 1, tzinfo=timezone.utc)
"""The zero of every moment in this package."""


def parse_utc(text: str) -> int:
    """Turns an ISO time into whole milliseconds since 1970 UTC. A time with no zone is read as UTC."""
    moment = datetime.fromisoformat(text)
    if moment.tzinfo is None:
        moment = moment.replace(tzinfo=timezone.utc)
    return (moment - EPOCH) // timedelta(milliseconds=1)


def format_utc(moment_ms: int) -> str:
    """Writes whole milliseconds as ``2026-12-12T00:27:55Z``, to the second."""
    moment = EPOCH + timedelta(milliseconds=moment_ms)
    return moment.strftime("%Y-%m-%dT%H:%M:%SZ")


def between(moments: Iterable[int], low: int, high: int) -> list[int]:
    """Returns the sorted moments that lie in ``low`` to ``high``, both ends included."""
    return sorted(moment for moment in moments if low <= moment <= high)


def stretches(moments: Iterable[int], idle_gap_hours: int = IDLE_GAP_HOURS) -> list[tuple[int, int]]:
    """Splits moments into runs with no gap over the limit, and keeps the runs that last any time."""
    limit = idle_gap_hours * MS_PER_HOUR
    ordered = sorted(set(moments))
    runs: list[tuple[int, int]] = []
    start = previous = None
    for moment in ordered:
        if previous is None:
            start = moment
        elif moment - previous > limit:
            if previous > start:
                runs.append((start, previous))
            start = moment
        previous = moment
    if previous is not None and previous > start:
        runs.append((start, previous))
    return runs


def counted_ms(moments: Iterable[int], idle_gap_hours: int = IDLE_GAP_HOURS) -> int:
    """Adds up the length of every stretch of the moments."""
    return sum(end - start for start, end in stretches(moments, idle_gap_hours))
