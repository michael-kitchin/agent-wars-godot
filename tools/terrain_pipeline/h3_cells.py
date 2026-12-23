"""List every H3 cell at one resolution.

Why this exists:
    The terrain, landmass, metadata and naming pipelines all start from the same full list of cells, so one function builds it.
When to use:
    At the start of a pipeline run that covers the whole world.
What to expect:
    The cells come back sorted and without repeats, so the order of CSV rows and staging does not change from run to run.
"""

from __future__ import annotations

import h3


def cells_at_resolution(resolution: int) -> list[str]:
    """
    Why this exists:
        Gives each pipeline the same deterministic list of cells.
    When to use:
        Once per resolution, before any cell is classified or named.
    What to expect:
        The children of every resolution-0 cell at ``resolution``, sorted as strings.
    """

    cells: list[str] = []
    for res0 in h3.get_res0_cells():
        cells.extend(h3.cell_to_children(res0, resolution))
    return sorted(set(cells))
