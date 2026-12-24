"""
Layer loaders that insert naming rows into the temporary SQLite tables.

Why this exists:
    Keeps the four ``_insert_*`` loaders (countries, states, cities and water) out of the file that holds the command line.
When to use:
    Called by ``run_naming_export`` in ``generate_hex_naming``.
What to expect:
    Each loader reads one Natural Earth shapefile and inserts rows into the open connection. Output order is unchanged.
"""

from __future__ import annotations

import logging
import sqlite3
from pathlib import Path

import fiona

from .country_codes import resolve_country_code
from .naming_inputs import (
    NamingScope,
    REQUIRED_FIELDS_BY_LAYER,
    _feature_geometry_wgs84,
    _feature_transformer,
    _h3_cell_for_city_point,
    _resolve_field_names,
    _scope_id_sets,
    _scoped_overlap_cells,
    _to_float,
    _to_int,
)
from .water_names import normalize_water_name as _normalize_water_name

LOGGER = logging.getLogger(__name__)


def _insert_countries(
    conn: sqlite3.Connection,
    countries_path: Path,
    *,
    code_by_adm0_a3: dict[str, str | None],
    scope: NamingScope,
) -> None:
    if not countries_path.is_file():
        raise FileNotFoundError(f"Country shapefile not found: {countries_path}")
    LOGGER.debug("Loading countries from %s", countries_path)
    strategic_ids, tactical_ids = _scope_id_sets(scope)
    with fiona.open(countries_path) as src:
        xy_transform = _feature_transformer(src)
        schema_props = (src.schema or {}).get("properties") or {}
        fields = _resolve_field_names(schema_props, REQUIRED_FIELDS_BY_LAYER["countries"])
        with conn:
            for idx, feature in enumerate(src, start=1):
                props = feature.get("properties") or {}
                name = props.get(fields["name"])
                if not name:
                    continue
                continent = props.get(fields["continent"])
                region = props.get(fields["subregion"])
                population = _to_float(props.get(fields["pop_est"]))
                scalerank = _to_int(props.get(fields["scalerank"]))
                code = resolve_country_code(props.get(fields["adm0_a3"]), props.get(fields["iso_a2"]), code_by_adm0_a3)

                geom_wgs84 = _feature_geometry_wgs84(feature.get("geometry"), xy_transform)
                if geom_wgs84 is None:
                    continue

                cells_res1, cells_res4 = _scoped_overlap_cells(geom_wgs84, scope, strategic_ids, tactical_ids)
                conn.executemany(
                    """
                    INSERT OR IGNORE INTO countries_res1(cell, name, continent, region, population, scalerank, country_code)
                    VALUES (?, ?, ?, ?, ?, ?, ?)
                    """,
                    [(cell, str(name), continent, region, population, scalerank, code) for cell in cells_res1],
                )
                conn.executemany(
                    """
                    INSERT OR IGNORE INTO countries_res4(cell, name, continent, region, population, scalerank, country_code)
                    VALUES (?, ?, ?, ?, ?, ?, ?)
                    """,
                    [(cell, str(name), continent, region, population, scalerank, code) for cell in cells_res4],
                )
                if idx % 25 == 0:
                    LOGGER.debug("Processed %d country features.", idx)


def _insert_states(
    conn: sqlite3.Connection,
    states_path: Path,
    *,
    code_by_adm0_a3: dict[str, str | None],
    scope: NamingScope,
) -> None:
    if not states_path.is_file():
        raise FileNotFoundError(f"State shapefile not found: {states_path}")
    LOGGER.debug("Loading states from %s", states_path)
    strategic_ids, tactical_ids = _scope_id_sets(scope)
    with fiona.open(states_path) as src:
        xy_transform = _feature_transformer(src)
        schema_props = (src.schema or {}).get("properties") or {}
        fields = _resolve_field_names(schema_props, REQUIRED_FIELDS_BY_LAYER["states"])
        with conn:
            for idx, feature in enumerate(src, start=1):
                props = feature.get("properties") or {}
                name = props.get(fields["name"])
                country = props.get(fields["admin"])
                if not name or not country:
                    continue
                scalerank = _to_int(props.get(fields["scalerank"]))
                code = resolve_country_code(props.get(fields["adm0_a3"]), None, code_by_adm0_a3)

                geom_wgs84 = _feature_geometry_wgs84(feature.get("geometry"), xy_transform)
                if geom_wgs84 is None:
                    continue

                cells_res1, cells_res4 = _scoped_overlap_cells(geom_wgs84, scope, strategic_ids, tactical_ids)
                conn.executemany(
                    """
                    INSERT OR IGNORE INTO states_res1(cell, name, country, scalerank, country_code)
                    VALUES (?, ?, ?, ?, ?)
                    """,
                    [(cell, str(name), str(country), scalerank, code) for cell in cells_res1],
                )
                conn.executemany(
                    """
                    INSERT OR IGNORE INTO states_res4(cell, name, country, scalerank, country_code)
                    VALUES (?, ?, ?, ?, ?)
                    """,
                    [(cell, str(name), str(country), scalerank, code) for cell in cells_res4],
                )
                if idx % 100 == 0:
                    LOGGER.debug("Processed %d state features.", idx)


def _insert_cities(
    conn: sqlite3.Connection,
    cities_path: Path,
    *,
    code_by_adm0_a3: dict[str, str | None],
    scope: NamingScope,
) -> None:
    if not cities_path.is_file():
        raise FileNotFoundError(f"City shapefile not found: {cities_path}")
    LOGGER.debug("Loading cities from %s", cities_path)
    _strategic_ids, tactical_ids = _scope_id_sets(scope)
    with fiona.open(cities_path) as src:
        xy_transform = _feature_transformer(src)
        schema_props = (src.schema or {}).get("properties") or {}
        fields = _resolve_field_names(schema_props, REQUIRED_FIELDS_BY_LAYER["cities"])
        with conn:
            for idx, feature in enumerate(src, start=1):
                props = feature.get("properties") or {}
                name = props.get(fields["name"])
                state = props.get(fields["adm1name"])
                country = props.get(fields["adm0name"])
                if not name:
                    continue
                population = _to_float(props.get(fields["pop_max"]))
                scalerank = _to_int(props.get(fields["scalerank"]))

                geom_wgs84 = _feature_geometry_wgs84(feature.get("geometry"), xy_transform)
                if geom_wgs84 is None:
                    continue
                cell = _h3_cell_for_city_point(geom_wgs84, scope.tactical_resolution)
                if cell is None:
                    continue
                if tactical_ids is not None and cell not in tactical_ids:
                    continue

                code = resolve_country_code(props.get(fields["adm0_a3"]), props.get(fields["iso_a2"]), code_by_adm0_a3)
                conn.execute(
                    """
                    INSERT OR IGNORE INTO cities_res4(cell, name, state, country, population, scalerank, country_code)
                    VALUES (?, ?, ?, ?, ?, ?, ?)
                    """,
                    (cell, str(name), state, country, population, scalerank, code),
                )
                if idx % 1000 == 0:
                    LOGGER.debug("Processed %d city features.", idx)


def _insert_water(
    conn: sqlite3.Connection,
    water_path: Path,
    water_type: str,
    *,
    scope: NamingScope,
) -> None:
    """
    Why this exists:
        Map lake or marine-polygon features to overlapping H3 cells for water naming metadata.
    When to use:
        Once per water shapefile during `run_pipeline` (lakes and marine polys).
    What to expect:
        Inserts rows into `water_res1` and `water_res4` with dedupe on (cell, name, type).
    """

    if not water_path.is_file():
        raise FileNotFoundError(f"Water shapefile not found: {water_path}")
    LOGGER.debug("Loading water (%s) from %s", water_type, water_path)
    strategic_ids, tactical_ids = _scope_id_sets(scope)
    with fiona.open(water_path) as src:
        xy_transform = _feature_transformer(src)
        schema_props = (src.schema or {}).get("properties") or {}
        fields = _resolve_field_names(schema_props, REQUIRED_FIELDS_BY_LAYER["water"])
        with conn:
            for idx, feature in enumerate(src, start=1):
                props = feature.get("properties") or {}
                name = props.get(fields["name"])
                if not name or not str(name).strip():
                    continue
                name = _normalize_water_name(str(name))
                scalerank = _to_int(props.get(fields["scalerank"]))

                geom_wgs84 = _feature_geometry_wgs84(feature.get("geometry"), xy_transform)
                if geom_wgs84 is None:
                    continue

                cells_res1, cells_res4 = _scoped_overlap_cells(geom_wgs84, scope, strategic_ids, tactical_ids)
                conn.executemany(
                    """
                    INSERT OR IGNORE INTO water_res1(cell, name, type, scalerank)
                    VALUES (?, ?, ?, ?)
                    """,
                    [(cell, str(name), water_type, scalerank) for cell in cells_res1],
                )
                conn.executemany(
                    """
                    INSERT OR IGNORE INTO water_res4(cell, name, type, scalerank)
                    VALUES (?, ?, ?, ?)
                    """,
                    [(cell, str(name), water_type, scalerank) for cell in cells_res4],
                )
                if idx % 100 == 0:
                    LOGGER.debug("Processed %d %s water features.", idx, water_type)
