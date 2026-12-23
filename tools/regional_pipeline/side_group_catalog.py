"""Side groups and origin levels for the 23 regional maps.

Membership is balanced on the packs' urban counts to within ±25% of an equal share,
and `regional_cli check` enforces this. Coordinate splits use province centroids. Named
splits use Natural Earth region, region_sub, or iso_3166_2.
"""

from __future__ import annotations

import logging
from dataclasses import dataclass

from .side_group_rules import (
    ORIGIN_GRAIN,
    SIDE_GROUP_RULES,
    OriginGrain,
    OriginLevel,
    SideGroupRule,
    fold_name,
)

LOGGER = logging.getLogger(__name__)


@dataclass(frozen=True)
class AdminArea:
    """
    Why this exists:
        Carry the shapefile fields a side-group rule can see, without a geometry.
    When to use:
        While matching a province to a group, and in tests that do not open a shapefile.
    What to expect:
        ``latitude`` and ``longitude`` are the province centroid. ``region`` may be empty.
    """

    # Natural Earth admin-0 code.
    adm0_a3: str
    # ISO 3166-2 code when the shapefile has one.
    iso_3166_2: str | None
    # Province name.
    name: str
    # Natural Earth ``region`` value.
    region: str | None
    # Natural Earth ``region_sub`` value.
    region_sub: str | None
    # Centroid latitude.
    latitude: float
    # Centroid longitude.
    longitude: float
    # ISO 3166-1 alpha-2 for the parent country.
    country_code: str


def _bounds_hold(rule: SideGroupRule, area: AdminArea) -> bool:
    """
    Why this exists:
        Apply an optional centroid box.
    When to use:
        From rule matching.
    What to expect:
        True when every set edge contains the centroid. An unset edge does not constrain.
    """

    if rule.lat_min is not None and area.latitude < rule.lat_min:
        return False
    if rule.lat_max is not None and area.latitude > rule.lat_max:
        return False
    if rule.lon_min is not None and area.longitude < rule.lon_min:
        return False
    if rule.lon_max is not None and area.longitude > rule.lon_max:
        return False
    return True


def _rule_matches(rule: SideGroupRule, area: AdminArea) -> bool:
    """
    Why this exists:
        Decide whether one province satisfies every constraint on a rule.
    When to use:
        While scanning rules in order.
    What to expect:
        False when any set constraint misses. A rule with no constraints does not match.
    """

    constrained = False
    if rule.countries:
        constrained = True
        if area.adm0_a3 not in rule.countries:
            return False
    if rule.regions:
        constrained = True
        if (area.adm0_a3, fold_name(area.region)) not in rule.regions:
            return False
    if rule.region_subs:
        constrained = True
        if (area.adm0_a3, fold_name(area.region_sub)) not in rule.region_subs:
            return False
    if rule.iso_codes:
        constrained = True
        if area.iso_3166_2 not in rule.iso_codes:
            return False
    if rule.missing_region:
        constrained = True
        if area.region:
            return False
    if rule.lat_min is not None or rule.lat_max is not None or rule.lon_min is not None or rule.lon_max is not None:
        constrained = True
        if not _bounds_hold(rule, area):
            return False
    return constrained


def side_group_for(region_id: str, area: AdminArea) -> SideGroupRule:
    """
    Why this exists:
        Resolve the side group for one province on one map.
    When to use:
        For every member province that covers tactical land.
    What to expect:
        The first matching rule.
    Exceptions:
        ``ValueError`` when the map is unknown or the province matches no rule.
    """

    LOGGER.debug(
        "side_group_for region=%s adm0=%s iso=%s name=%s.",
        region_id,
        area.adm0_a3,
        area.iso_3166_2,
        area.name,
    )
    rules = SIDE_GROUP_RULES.get(region_id)
    if rules is None:
        raise ValueError(f"No side-group rules for {region_id}.")
    for rule in rules:
        if _rule_matches(rule, area):
            return rule
    raise ValueError(
        f"{region_id}: no side group for {area.adm0_a3} {area.iso_3166_2} {area.name!r} "
        f"region={area.region!r} sub={area.region_sub!r} lat={area.latitude} lon={area.longitude}."
    )


def origin_level_for(region_id: str, adm0_a3: str) -> OriginLevel:
    """
    Why this exists:
        Choose admin-1, region, or country as the origin grain.
    When to use:
        After a tactical cell has a winning province.
    What to expect:
        ``admin1``, ``region``, or ``country``. An unknown map returns ``country``.
    """

    LOGGER.debug("origin_level_for region=%s adm0=%s.", region_id, adm0_a3)
    grain = ORIGIN_GRAIN.get(region_id, OriginGrain())
    if adm0_a3 in grain.admin1:
        return "admin1"
    if adm0_a3 in grain.region:
        return "region"
    return "country"


def origin_identity(region_id: str, area: AdminArea) -> tuple[str, str, str | None]:
    """
    Why this exists:
        Build the origin id, display name, and optional ISO 3166-2 code for a province.
    When to use:
        When a tactical cell's winning province is known.
    What to expect:
        Admin-1 ids are the ISO 3166-2 code. Region ids are ``ISO2:region name``.
        Country ids are the alpha-2 code. The third value is the ISO 3166-2 code only for admin-1 origins.
    Exceptions:
        ``ValueError`` when the grain needs a code or region name that is missing.
    """

    LOGGER.debug("origin_identity region=%s adm0=%s iso=%s.", region_id, area.adm0_a3, area.iso_3166_2)
    level = origin_level_for(region_id, area.adm0_a3)
    if level == "admin1":
        if not area.iso_3166_2:
            raise ValueError(f"{region_id}: {area.name!r} has no iso_3166_2.")
        return area.iso_3166_2, area.name, area.iso_3166_2
    if level == "region":
        if not area.country_code:
            raise ValueError(f"{region_id}: {area.adm0_a3} has no country code.")
        if not area.region:
            if area.iso_3166_2:
                return area.iso_3166_2, area.name, area.iso_3166_2
            return area.country_code, area.name, None
        return f"{area.country_code}:{area.region}", area.region, None
    if not area.country_code:
        raise ValueError(f"{region_id}: {area.adm0_a3} has no country code.")
    return area.country_code, area.country_code, None


def groups_for_region(region_id: str) -> tuple[SideGroupRule, ...]:
    """
    Why this exists:
        List each side group once, in catalog order.
    When to use:
        When writing the manifest ``side_groups`` array.
    What to expect:
        One rule per distinct group id. Later duplicate ids are omitted.
    Exceptions:
        ``ValueError`` when the map is unknown.
    """

    LOGGER.debug("groups_for_region region=%s.", region_id)
    rules = SIDE_GROUP_RULES.get(region_id)
    if rules is None:
        raise ValueError(f"No side-group rules for {region_id}.")
    seen: set[str] = set()
    unique: list[SideGroupRule] = []
    for rule in rules:
        if rule.group_id in seen:
            continue
        seen.add(rule.group_id)
        unique.append(rule)
    return tuple(unique)
