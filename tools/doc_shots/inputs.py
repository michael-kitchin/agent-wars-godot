"""Makes the inputs that shots need, once per run, in the scratch folder."""

from __future__ import annotations

from pathlib import Path

from tools.doc_shots.manifest import ShotError


def make_inputs(scratch: Path, names: set[str]) -> dict[str, list[str]]:
    """Makes each named input and returns the launch options that open it. No shot needs one yet."""
    if names:
        raise ShotError(f"The input {sorted(names)[0]} cannot be made yet.")
    return {}
