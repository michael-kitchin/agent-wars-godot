"""
CSV and staging-table writers for the terrain pipeline.

Why this exists:
    Keeps the terrain row type and the writers of its CSV, QA and database outputs apart from the phase sequence.
When to use:
    Called by ``TerrainPipeline`` after each phase has classified its cells.
What to expect:
    Each function takes the pipeline configuration and the rows, writes one output and returns nothing. Row order and file text are unchanged.
"""

from __future__ import annotations

import csv
from dataclasses import dataclass
from pathlib import Path
from typing import Dict, Sequence

from .config import PipelineConfig, TERRAIN_ENUM
from .db import ensure_schema, open_connection, resolve_db_runtime_config

@dataclass(frozen=True)
class TerrainRecord:
    """
    Why this exists:
        Keep terrain rows structured before CSV/database writes.
    When to use:
        During phase-4 and phase-5 terrain export.
    What to expect:
        Holds canonical string fields used in output schemas.
    """

    h3_index: str
    terrain: str
    parent_h3: str | None = None
    parent_terrain: str | None = None


def write_base_csv(config: PipelineConfig, rows: Sequence[TerrainRecord]) -> None:
    path = config.output_dir / config.base_csv_filename
    with path.open("w", encoding="utf-8", newline="") as f:
        writer = csv.writer(f, lineterminator="\n")
        writer.writerow(["h3_index", "terrain"])
        for row in rows:
            writer.writerow([row.h3_index, row.terrain])


def write_exceptions_csv(config: PipelineConfig, rows: Sequence[TerrainRecord]) -> None:
    path = config.output_dir / config.exceptions_csv_filename
    with path.open("w", encoding="utf-8", newline="") as f:
        writer = csv.writer(f, lineterminator="\n")
        writer.writerow(["h3_index", "parent_h3", "terrain", "parent_terrain"])
        for row in rows:
            writer.writerow([row.h3_index, row.parent_h3, row.terrain, row.parent_terrain])


def write_terrain_counts_csv(rows: Sequence[TerrainRecord], out_path: Path) -> None:
    counts: Dict[str, int] = {k: 0 for k in TERRAIN_ENUM}
    for row in rows:
        counts[row.terrain] += 1
    with out_path.open("w", encoding="utf-8", newline="") as f:
        writer = csv.writer(f, lineterminator="\n")
        writer.writerow(["terrain", "count"])
        for terrain in sorted(counts.keys()):
            writer.writerow([terrain, counts[terrain]])


def write_parent_child_match_rates_csv(config: PipelineConfig, total: int, same_count: int, diff_count: int) -> None:
    path = config.qa_dir / "parent_child_match_rates.csv"
    same_pct = (same_count / total * 100.0) if total else 0.0
    diff_pct = (diff_count / total * 100.0) if total else 0.0
    with path.open("w", encoding="utf-8", newline="") as f:
        writer = csv.writer(f, lineterminator="\n")
        writer.writerow(["metric", "value"])
        writer.writerow(["total_children", total])
        writer.writerow(["matching_parent_count", same_count])
        writer.writerow(["matching_parent_percent", f"{same_pct:.6f}"])
        writer.writerow(["exception_count", diff_count])
        writer.writerow(["exception_percent", f"{diff_pct:.6f}"])


def stage_base_table(config: PipelineConfig, rows: Sequence[TerrainRecord]) -> None:
    runtime = resolve_db_runtime_config(config.db)
    conn = open_connection(runtime)
    try:
        ensure_schema(conn, config.schema_name)
        with conn.cursor() as cur:
            cur.execute(
                f'DROP TABLE IF EXISTS "{config.schema_name}".terrain_res1_base'
            )
            cur.execute(
                f'CREATE TABLE "{config.schema_name}".terrain_res1_base ('
                "h3_index text PRIMARY KEY, terrain text NOT NULL CHECK (terrain IN ("
                "'water', 'coastal', 'plains', 'urban', 'forest', 'mountain', 'desert', 'arctic'"
                ")))"
            )
            cur.executemany(
                f'INSERT INTO "{config.schema_name}".terrain_res1_base (h3_index, terrain) VALUES (%s, %s)',
                [(r.h3_index, r.terrain) for r in rows],
            )
        conn.commit()
    finally:
        conn.close()


def stage_exceptions_table(config: PipelineConfig, rows: Sequence[TerrainRecord]) -> None:
    runtime = resolve_db_runtime_config(config.db)
    conn = open_connection(runtime)
    try:
        ensure_schema(conn, config.schema_name)
        with conn.cursor() as cur:
            cur.execute(
                f'DROP TABLE IF EXISTS "{config.schema_name}".terrain_res4_exceptions'
            )
            cur.execute(
                f'CREATE TABLE "{config.schema_name}".terrain_res4_exceptions ('
                "h3_index text PRIMARY KEY, parent_h3 text NOT NULL, "
                "terrain text NOT NULL CHECK (terrain IN ("
                "'water', 'coastal', 'plains', 'urban', 'forest', 'mountain', 'desert', 'arctic'"
                ")), parent_terrain text NOT NULL CHECK (parent_terrain IN ("
                "'water', 'coastal', 'plains', 'urban', 'forest', 'mountain', 'desert', 'arctic'"
                ")))"
            )
            cur.executemany(
                f'INSERT INTO "{config.schema_name}".terrain_res4_exceptions '
                "(h3_index, parent_h3, terrain, parent_terrain) VALUES (%s, %s, %s, %s)",
                [(r.h3_index, r.parent_h3, r.terrain, r.parent_terrain) for r in rows],
            )
        conn.commit()
    finally:
        conn.close()
