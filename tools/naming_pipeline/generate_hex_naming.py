"""
Generate per-hex naming JSON for res-1 and res-4.

This pipeline builds naming metadata from Natural Earth shapefiles:
- Countries: ne_10m_admin_0_countries.shp
- States: ne_10m_admin_1_states_provinces.shp
- Cities: ne_10m_populated_places.shp (res-4 only)
- Lakes: ne_10m_lakes.shp
- Marine polys (oceans/seas): ne_10m_geography_marine_polys.shp

Country, state, and city rows carry `country_code` (ISO 3166-1 alpha-2, uppercase,
or null when Natural Earth has no code); see `country_codes.py`.
"""

from __future__ import annotations

import argparse
import logging
import shutil
from pathlib import Path

from tools.repo_paths import DEFAULT_DATA_ROOT
from tools.terrain_pipeline.h3_cells import cells_at_resolution

from .naming_inputs import (
    REQUIRED_FIELDS_BY_LAYER,
    NamingScope,
    _load_country_code_by_adm0_a3,
    _open_temp_db,
    _resolve_field_names,  # noqa: F401 - kept importable here for the tests
    _validate_layer_fields,
)
from .naming_json_writers import write_strategic_naming_json, write_tactical_naming_json
from .naming_layers import _insert_cities, _insert_countries, _insert_states, _insert_water
from .naming_tables import init_naming_tables as _init_tables  # noqa: F401 - kept importable here for the tests
from .water_names import normalize_water_name as _normalize_water_name  # noqa: F401 - kept importable here for the tests

LOGGER = logging.getLogger(__name__)

DEFAULT_OUTPUT_RES1 = Path("data/generated/terrain_res1_naming.json")
DEFAULT_OUTPUT_RES4 = Path("data/generated/terrain_res4_naming.json")

COUNTRIES_SHP = "ne_10m_admin_0_countries.shp"
STATES_SHP = "ne_10m_admin_1_states_provinces.shp"
CITIES_SHP = "ne_10m_populated_places.shp"
LAKES_SHP = "ne_10m_lakes.shp"
MARINE_POLYS_SHP = "ne_10m_geography_marine_polys.shp"


def configure_logging(verbose: bool) -> None:
    """
    Why this exists:
        Provide consistent logging behavior for this pipeline entrypoint.
    When to use:
        At CLI startup before any processing.
    What to expect:
        INFO logs by default and DEBUG logs with `--verbose`.
    """

    level = logging.DEBUG if verbose else logging.INFO
    logging.basicConfig(level=level, format="%(asctime)s %(levelname)s %(name)s - %(message)s")
    # Keep third-party internals from drowning pipeline debug logs.
    logging.getLogger("fiona").setLevel(logging.INFO)


def run_pipeline(
    *,
    data_root: Path,
    output_res1: Path,
    output_res4: Path,
    max_child_cells: int | None = None,
) -> None:
    """
    Why this exists:
        Execute the full naming export in one deterministic flow.
    When to use:
        Called from CLI `run` command.
    What to expect:
        Writes `terrain_res1_naming.json` and `terrain_res4_naming.json` with stable row ordering.
    """

    scope = global_naming_scope(max_child_cells)
    run_naming_export(
        data_root=data_root,
        scope=scope,
        output_strategic=output_res1,
        output_tactical=output_res4,
    )


def global_naming_scope(max_child_cells: int | None) -> NamingScope:
    """
    Why this exists:
        Build the cell lists the global naming files use, including the optional tactical cap.
    When to use:
        From ``run_pipeline`` before ``run_naming_export``.
    What to expect:
        Strategic cells are the full resolution-1 set even when tactical cells are capped.
        ``filter_cells`` is true only when the tactical list is capped. ``clip_bounds`` is ``None``.
    """

    LOGGER.debug("Building global naming scope (max_child_cells=%s).", max_child_cells)
    strategic_cells = tuple(cells_at_resolution(1))
    tactical_cells = cells_at_resolution(4)
    if max_child_cells is not None:
        tactical_cells = tactical_cells[: max(0, max_child_cells)]
    LOGGER.info("Prepared %d res1 cells and %d res4 cells.", len(strategic_cells), len(tactical_cells))
    return NamingScope(
        strategic_resolution=1,
        tactical_resolution=4,
        strategic_cells=strategic_cells,
        tactical_cells=tuple(tactical_cells),
        filter_cells=max_child_cells is not None,
        clip_bounds=None,
    )


def run_naming_export(
    *,
    data_root: Path,
    scope: NamingScope,
    output_strategic: Path,
    output_tactical: Path,
) -> None:
    """
    Why this exists:
        Insert Natural Earth rows for one scope and write both naming files.
    When to use:
        After ``NamingScope`` is known, for the global pack or a regional pack.
    What to expect:
        Writes the two JSON files. Raises ``FileNotFoundError`` when a shapefile is missing.
    """

    LOGGER.debug(
        "Running naming export for resolutions %d/%d (%d strategic cells, %d tactical cells).",
        scope.strategic_resolution,
        scope.tactical_resolution,
        len(scope.strategic_cells),
        len(scope.tactical_cells),
    )
    countries_path = data_root / COUNTRIES_SHP
    states_path = data_root / STATES_SHP
    cities_path = data_root / CITIES_SHP
    lakes_path = data_root / LAKES_SHP
    marine_polys_path = data_root / MARINE_POLYS_SHP
    conn, temp_dir = _open_temp_db()
    try:
        LOGGER.debug("Using temporary SQLite database at %s.", temp_dir)
        _init_tables(conn)
        code_by_adm0_a3 = _load_country_code_by_adm0_a3(countries_path)
        _insert_countries(conn, countries_path, code_by_adm0_a3=code_by_adm0_a3, scope=scope)
        _insert_states(conn, states_path, code_by_adm0_a3=code_by_adm0_a3, scope=scope)
        _insert_cities(conn, cities_path, code_by_adm0_a3=code_by_adm0_a3, scope=scope)
        _insert_water(conn, lakes_path, "lake", scope=scope)
        _insert_water(conn, marine_polys_path, "ocean", scope=scope)
        LOGGER.info("Writing res1 naming JSON to %s", output_strategic)
        write_strategic_naming_json(conn, list(scope.strategic_cells), output_strategic, resolution=scope.strategic_resolution)
        LOGGER.info("Writing res4 naming JSON to %s", output_tactical)
        write_tactical_naming_json(conn, list(scope.tactical_cells), output_tactical, resolution=scope.tactical_resolution)
    finally:
        conn.close()
        shutil.rmtree(temp_dir, ignore_errors=True)


def build_parser() -> argparse.ArgumentParser:
    """
    Why this exists:
        Define a clear CLI contract for validation and generation.
    When to use:
        At process startup before parsing command-line arguments.
    What to expect:
        Supports `validate` and `run` commands with optional debug limit for res4.
    """

    parser = argparse.ArgumentParser(
        description="Generate per-hex naming JSON for res1 and res4 from Natural Earth shapefiles.",
    )
    sub = parser.add_subparsers(dest="command", required=True)

    validate_p = sub.add_parser("validate", help="Validate required input shapefiles exist.")
    validate_p.add_argument("--verbose", action="store_true", help="Enable debug logs.")
    validate_p.add_argument("--data-root", type=Path, default=DEFAULT_DATA_ROOT)

    run_p = sub.add_parser("run", help="Generate naming JSON outputs.")
    run_p.add_argument("--verbose", action="store_true", help="Enable debug logs.")
    run_p.add_argument("--data-root", type=Path, default=DEFAULT_DATA_ROOT)
    run_p.add_argument("--output-res1", type=Path, default=DEFAULT_OUTPUT_RES1)
    run_p.add_argument("--output-res4", type=Path, default=DEFAULT_OUTPUT_RES4)
    run_p.add_argument(
        "--max-child-cells",
        type=int,
        default=None,
        help="Optional cap on res4 cells (debug/dry-run only).",
    )
    return parser


def _validate_inputs(data_root: Path) -> None:
    needed = (
        data_root / COUNTRIES_SHP,
        data_root / STATES_SHP,
        data_root / CITIES_SHP,
        data_root / LAKES_SHP,
        data_root / MARINE_POLYS_SHP,
    )
    missing = [str(p) for p in needed if not p.is_file()]
    if missing:
        raise FileNotFoundError("Missing required shapefiles:\n" + "\n".join(missing))
    _validate_layer_fields(data_root / COUNTRIES_SHP, REQUIRED_FIELDS_BY_LAYER["countries"])
    _validate_layer_fields(data_root / STATES_SHP, REQUIRED_FIELDS_BY_LAYER["states"])
    _validate_layer_fields(data_root / CITIES_SHP, REQUIRED_FIELDS_BY_LAYER["cities"])
    _validate_layer_fields(data_root / LAKES_SHP, REQUIRED_FIELDS_BY_LAYER["water"])
    _validate_layer_fields(data_root / MARINE_POLYS_SHP, REQUIRED_FIELDS_BY_LAYER["water"])


def main(argv: list[str] | None = None) -> int:
    """
    Why this exists:
        Provide a standalone entrypoint for naming data generation.
    When to use:
        Run via `python -m tools.naming_pipeline.generate_hex_naming ...`.
    What to expect:
        Returns 0 on success and non-zero on validation or runtime failures.
    """

    parser = build_parser()
    args = parser.parse_args(argv)
    configure_logging(verbose=getattr(args, "verbose", False))
    data_root: Path = args.data_root
    try:
        if args.command == "validate":
            LOGGER.debug("Validating naming pipeline inputs at %s.", data_root)
            _validate_inputs(data_root)
            LOGGER.info("Naming pipeline validation passed.")
            return 0

        if args.command == "run":
            LOGGER.debug(
                "Running naming pipeline with data_root=%s output_res1=%s output_res4=%s max_child_cells=%s",
                data_root,
                args.output_res1,
                args.output_res4,
                args.max_child_cells,
            )
            _validate_inputs(data_root)
            run_pipeline(
                data_root=data_root,
                output_res1=args.output_res1,
                output_res4=args.output_res4,
                max_child_cells=args.max_child_cells,
            )
            LOGGER.info("Naming pipeline export complete.")
            return 0

        parser.error(f"Unknown command: {args.command}")
        return 2
    except Exception as exc:  # noqa: BLE001
        LOGGER.error("Naming pipeline failed: %s", exc, exc_info=True)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
