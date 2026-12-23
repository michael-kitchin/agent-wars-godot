"""
Shapefile reading and H3 overlap helpers for the hex naming export.

Why this exists:
    Keeps the field checks, geometry conversion, scope clipping and overlap lists apart from the layer loaders and the command line.
When to use:
    Imported by ``generate_hex_naming`` and ``naming_layers``; it has no command line of its own.
What to expect:
    Pure helpers plus the ``NamingScope`` value and the required field list. Nothing here writes output.
"""

from __future__ import annotations

import sqlite3
import tempfile
from collections.abc import Callable
from dataclasses import dataclass
from pathlib import Path
from typing import Any

import fiona
import h3
from pyproj import CRS, Transformer
from shapely.geometry import Point, shape
from shapely.geometry.base import BaseGeometry
from shapely.ops import transform

from tools.terrain_pipeline.geometry_bounds import bounds_intersect, clip_polygonal_to_bounds

from .country_codes import build_country_code_by_adm0_a3

WGS84 = CRS.from_epsg(4326)


@dataclass(frozen=True)
class NamingScope:
    """
    Why this exists:
        Carry the resolutions, cell lists, and optional clip for one naming export.
    When to use:
        Pass one scope into ``run_naming_export``. The global pack uses ``global_naming_scope``.
    What to expect:
        ``filter_cells`` limits inserts to the cell tuples. ``clip_bounds`` of ``None`` leaves polygons unclipped.
    """

    # H3 resolution for countries, states, and water at the strategic level.
    strategic_resolution: int
    # H3 resolution for the tactical file, including city points.
    tactical_resolution: int
    # Strategic cells to write, sorted.
    strategic_cells: tuple[str, ...]
    # Tactical cells to write, sorted.
    tactical_cells: tuple[str, ...]
    # When True, rows outside the cell sets above are skipped on insert.
    filter_cells: bool
    # WGS84 bounds for clipping polygons before H3 overlap. None means no clip.
    clip_bounds: tuple[float, float, float, float] | None



# Canonical shapefile fields each layer must provide. Lookup is case-insensitive.
REQUIRED_FIELDS_BY_LAYER: dict[str, tuple[str, ...]] = {
    "countries": ("name", "continent", "subregion", "pop_est", "scalerank", "adm0_a3", "iso_a2", "iso_a2_eh"),
    "states": ("name", "admin", "scalerank", "adm0_a3"),
    "cities": ("name", "adm1name", "adm0name", "pop_max", "scalerank", "adm0_a3", "iso_a2"),
    "water": ("name", "scalerank"),
}



def _to_float(value: object) -> float | None:
    if value is None:
        return None
    try:
        return float(value)
    except (TypeError, ValueError):
        return None


def _to_int(value: object) -> int | None:
    if value is None:
        return None
    try:
        return int(float(value))
    except (TypeError, ValueError):
        return None


def _feature_transformer(src: fiona.Collection) -> Callable[[float, float], tuple[float, float]] | None:
    if src.crs is None:
        return None
    source_crs = CRS.from_user_input(src.crs)
    if source_crs.equals(WGS84):
        return None
    transformer = Transformer.from_crs(source_crs, WGS84, always_xy=True)
    return transformer.transform


def _feature_geometry_wgs84(
    feature_geometry: object,
    xy_transform: Callable[[float, float], tuple[float, float]] | None,
) -> BaseGeometry | None:
    if feature_geometry is None:
        return None
    geom = shape(feature_geometry)
    if geom.is_empty:
        return None
    if xy_transform is not None:
        geom = transform(xy_transform, geom)
    if not geom.is_valid:
        geom = geom.buffer(0)
    if geom.is_empty:
        return None
    return geom


def _h3_overlap_cells(geom_wgs84: BaseGeometry, resolution: int) -> list[str]:
    h3shape = h3.geo_to_h3shape(geom_wgs84.__geo_interface__)
    return list(h3.h3shape_to_cells_experimental(h3shape, resolution, contain="overlap"))


def _h3_cell_for_city_point(geom_wgs84: BaseGeometry, resolution: int) -> str | None:
    city_point: Point
    if isinstance(geom_wgs84, Point):
        city_point = geom_wgs84
    else:
        city_point = geom_wgs84.representative_point()
    return h3.latlng_to_cell(city_point.y, city_point.x, resolution)


def _open_temp_db() -> tuple[sqlite3.Connection, Path]:
    temp_dir = Path(tempfile.mkdtemp(prefix="hex_naming_"))
    db_path = temp_dir / "naming.sqlite"
    conn = sqlite3.connect(db_path)
    conn.execute("PRAGMA journal_mode = WAL")
    conn.execute("PRAGMA synchronous = NORMAL")
    conn.execute("PRAGMA temp_store = MEMORY")
    return conn, temp_dir


def _resolve_field_names(
    schema_props: dict[str, Any],
    required_fields: tuple[str, ...],
) -> dict[str, str]:
    """
    Why this exists:
        Resolve canonical field names to actual DBF keys regardless of case differences.
    When to use:
        During input validation and while extracting feature properties.
    What to expect:
        Returns a map of canonical field name -> concrete schema key.
    """

    casefold_key_map = {k.casefold(): k for k in schema_props.keys()}
    missing_fields: list[str] = []
    resolved: dict[str, str] = {}
    for required in required_fields:
        actual = casefold_key_map.get(required.casefold())
        if actual is None:
            missing_fields.append(required)
        else:
            resolved[required] = actual
    if missing_fields:
        raise ValueError(
            f"Shapefile is missing required fields: {', '.join(missing_fields)}"
        )
    return resolved


def _validate_layer_fields(shapefile_path: Path, required_fields: tuple[str, ...]) -> None:
    """
    Why this exists:
        Fail fast when Natural Earth schema changes or wrong files are supplied.
    When to use:
        During CLI validation, before expensive H3 mapping and JSON writing begins.
    What to expect:
        Raises ValueError naming missing fields if the shapefile contract is broken.
    """

    with fiona.open(shapefile_path) as src:
        schema_props = (src.schema or {}).get("properties") or {}
    try:
        _resolve_field_names(schema_props, required_fields)
    except ValueError as exc:
        raise ValueError(f"Shapefile {shapefile_path} {exc}") from exc


def _load_country_code_by_adm0_a3(countries_path: Path) -> dict[str, str | None]:
    """
    Why this exists:
        States and cities only carry `ADM0_A3`; their codes come from the countries layer.
    When to use:
        Once in `run_pipeline`, before inserting countries, states, and cities.
    What to expect:
        Returns `ADM0_A3` -> uppercase alpha-2 code (or `None`); raises if fields are missing.
    """

    with fiona.open(countries_path) as src:
        schema_props = (src.schema or {}).get("properties") or {}
        fields = _resolve_field_names(schema_props, ("adm0_a3", "iso_a2_eh", "iso_a2"))
        return build_country_code_by_adm0_a3(
            (
                (props.get(fields["adm0_a3"]), props.get(fields["iso_a2_eh"]), props.get(fields["iso_a2"]))
                for props in ((feature.get("properties") or {}) for feature in src)
            )
        )


def _scope_id_sets(scope: NamingScope) -> tuple[frozenset[str] | None, frozenset[str] | None]:
    """
    Why this exists:
        Build the strategic and tactical membership sets once per insert, not once per feature.
    When to use:
        At the start of each insert function.
    What to expect:
        ``(None, None)`` when filtering is off, which keeps every overlap cell.
    """

    if not scope.filter_cells:
        return None, None
    return frozenset(scope.strategic_cells), frozenset(scope.tactical_cells)


def _clip_for_scope(geom: BaseGeometry, scope: NamingScope) -> BaseGeometry | None:
    """
    Why this exists:
        Limit polygon overlap work to a regional box without changing the global path.
    When to use:
        Before ``_h3_overlap_cells`` for country, state, and water polygons.
    What to expect:
        The original geometry when ``clip_bounds`` is ``None``. ``None`` when the feature misses the box
        or the clip is empty.
    """

    if scope.clip_bounds is None:
        return geom
    if not bounds_intersect(geom.bounds, scope.clip_bounds):
        return None
    clipped = clip_polygonal_to_bounds(geom, scope.clip_bounds)
    if clipped.is_empty:
        return None
    return clipped


def _scoped_overlap_cells(
    geom: BaseGeometry,
    scope: NamingScope,
    strategic_ids: frozenset[str] | None,
    tactical_ids: frozenset[str] | None,
) -> tuple[list[str], list[str]]:
    """
    Why this exists:
        Map one polygon to strategic and tactical cells under the scope's filters.
    When to use:
        Inside country, state, and water inserts.
    What to expect:
        Two lists. A strategic cell is kept only against ``strategic_ids``, and a tactical cell only
        against ``tactical_ids``. The lists are empty when the clip drops the polygon.
    """

    prepared = _clip_for_scope(geom, scope)
    if prepared is None:
        return [], []
    strategic_cells = _h3_overlap_cells(prepared, scope.strategic_resolution)
    tactical_cells = _h3_overlap_cells(prepared, scope.tactical_resolution)
    if strategic_ids is not None:
        strategic_cells = [cell for cell in strategic_cells if cell in strategic_ids]
    if tactical_ids is not None:
        tactical_cells = [cell for cell in tactical_cells if cell in tactical_ids]
    return strategic_cells, tactical_cells
