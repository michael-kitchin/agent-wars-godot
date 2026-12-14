using System.Collections.Immutable;
using AgentWars.Core.Briefings.Options;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Units;

/// <summary>One suggested standing order for a unit that has none.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>OrderlessMissionSuggestion</c>: a march to a hex, or a defend at one.</para>
/// <para>When to use: Read by the Standing Order Status section and counted by the attention flags.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="March">True for a march, false for a defend.</param>
/// <param name="Destination">The destination, or the hex to defend.</param>
public readonly record struct OrderlessSuggestion(bool March, HexCell Destination);

/// <summary>Suggests a destination for each unit that has no standing order.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>orderlessUnitSuggestions.ts</c>: a march that touches the nearest enemy, the campaign's order, a march that closes on the nearest enemy, or a blind march toward an enemy home.</para>
/// <para>When to use: When standing orders are on, once for each briefing.</para>
/// <para>Expected outcome: A suggestion for each unit that has one, in the order of the units asked about.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OrderlessSuggestions
{
    /// <summary>The most water a hex may have for a blind march by land.</summary>
    /// <remarks>
    /// <para>Purpose: Uses the same water share that the map loader allows for a land hex, so a suggested march never ends on a mostly watery hex.</para>
    /// <para>When to use: By <see cref="Passable"/> when it checks a hex for a land unit.</para>
    /// <para>Expected outcome: The loader's maximum water percent of a land hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double LandWaterLimit = GameMapLoader.LandMaxWaterPercent;

    /// <summary>Builds the orderless action sets for a briefing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>collectOrderlessMissionContext</c>: the units with a one-step move row, the units with an air-strike row and the suggestions.</para>
    /// <para>When to use: By the briefing when standing orders are on.</para>
    /// <para>Expected outcome: The action sets and the suggestions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="rows">The seat's merged option rows.</param>
    /// <param name="plan">The campaign plan, or null.</param>
    /// <param name="orderlessIds">The units that have no order and are not held.</param>
    public static (OrderlessAction Action, IReadOnlyDictionary<string, OrderlessSuggestion> Suggestions) Collect(CommanderView view, ImmutableArray<OptionTableRow> rows, CampaignPlan? plan, IReadOnlyList<UnitId> orderlessIds)
    {
        ArgumentNullException.ThrowIfNull(view);
        IReadOnlySet<string> airStrikes = AirStrikeUnitIds(rows);
        HashSet<string> oneStep = [.. rows.Where(row => row.Actions.Split(',').Select(label => label.Trim()).Any(label => label is OptionRows.Advance or OptionRows.Approach or OptionRows.MoveMelee)).Select(row => row.UnitId)];
        Dictionary<string, OrderlessSuggestion> suggestions = Suggest(view, orderlessIds, plan, airStrikes);
        return (new OrderlessAction(new HashSet<string>(suggestions.Keys, StringComparer.Ordinal), oneStep, airStrikes), suggestions);
    }

    /// <summary>Lists the units that have an air-strike row.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>collectBestOptionsAirStrikeUnitIds</c>, which the status table needs even when standing orders are off.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The unit IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The seat's merged option rows.</param>
    public static IReadOnlySet<string> AirStrikeUnitIds(ImmutableArray<OptionTableRow> rows) =>
        new HashSet<string>(rows.Where(row => row.Actions.Split(',').Select(label => label.Trim()).Contains(OptionRows.AirStrike)).Select(row => row.UnitId), StringComparer.Ordinal);

    /// <summary>Suggests a destination for each unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>suggestApproachDestinationsForOrderlessUnits</c>. A unit that cannot march gets a defend at its own hex when it is an air unit and nothing otherwise.</para>
    /// <para>When to use: By <see cref="Collect"/> and the Standing Order Status section.</para>
    /// <para>Expected outcome: The suggestions by unit ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="unitIds">The units to suggest for.</param>
    /// <param name="plan">The campaign plan, or null.</param>
    /// <param name="airStrikes">The units with an air-strike row.</param>
    public static Dictionary<string, OrderlessSuggestion> Suggest(CommanderView view, IReadOnlyList<UnitId> unitIds, CampaignPlan? plan, IReadOnlySet<string> airStrikes)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(unitIds);
        ArgumentNullException.ThrowIfNull(airStrikes);
        Dictionary<string, OrderlessSuggestion> found = new(StringComparer.Ordinal);
        if (unitIds.Count == 0)
        {
            return found;
        }

        Owner own = Owner.Of(view.Seat);
        ActionIndex index = ActionIndex.For(view);
        HashSet<HexCell> enemy = [.. index.EnemyUnitsByHex.Keys];
        HashSet<HexCell> stayPut = OptionRows.StayPut(index);
        MovementGround ground = new(view.Map, view.Perspective.KnownDamage());
        MovementPace pace = MovementPace.Of(view.Map, view.State);
        HashSet<HexCell> homes = [.. view.State.Seats.Where(other => other.Id != view.Seat && other.IsActive).SelectMany(other => other.Home.Hexes)];
        foreach (UnitId id in unitIds)
        {
            MatchUnit? unit = view.Units.FirstOrDefault(candidate => candidate.Id == id && candidate.Owner == own);
            if (unit is null || unit.Carrier is not null && unit.Type is UnitType.Infantry or UnitType.Armor)
            {
                continue;
            }

            CampaignOrder? campaign = CampaignRules.OrderFor(plan, new CampaignUnit(unit.Id, unit.Cell));
            OrderlessSuggestion? suggestion = null;
            if (unit.Type is UnitType.Air or UnitType.Missile)
            {
                suggestion = unit.Type == UnitType.Air ? new OrderlessSuggestion(false, unit.Cell) : null;
            }
            else if (enemy.Count > 0)
            {
                List<HexCell> legal = [.. OneTurnMoves.Destinations(ground, unit.Type, unit.Cell, pace.RangeOf(unit)).Where(cell => cell != unit.Cell)];
                HexCell? contact = Closing(unit.Cell, legal.Where(enemy.Contains), enemy);
                suggestion = contact is { } touch ? new OrderlessSuggestion(true, touch)
                    : campaign is { } order ? new OrderlessSuggestion(order.March, order.Destination)
                    : Closing(unit.Cell, legal.Where(cell => !enemy.Contains(cell) && !stayPut.Contains(cell)), enemy) is { } approach ? new OrderlessSuggestion(true, approach) : null;
            }
            else if (campaign is { } order)
            {
                suggestion = new OrderlessSuggestion(order.March, order.Destination);
            }
            else if (BlindHomeHex(view, unit, homes) is { } blind)
            {
                suggestion = new OrderlessSuggestion(true, blind);
            }

            if (suggestion is { } chosen)
            {
                found[Storage.StoredText.Of(unit.Id)] = chosen;
            }
        }

        return found;
    }

    /// <summary>Picks the closing hex nearest the unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>bestClosingDestination</c>: of the hexes that close on the nearest enemy, the one at the shortest hop distance, the lower hex winning a tie.</para>
    /// <para>When to use: By <see cref="Suggest"/>.</para>
    /// <para>Expected outcome: The hex, or null when no candidate closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit's hex.</param>
    /// <param name="candidates">The legal hexes to choose from.</param>
    /// <param name="enemy">The hexes that hold observed enemies.</param>
    private static HexCell? Closing(HexCell unit, IEnumerable<HexCell> candidates, HashSet<HexCell> enemy)
    {
        HexCell? best = null;
        int bestDistance = int.MaxValue;
        foreach (HexCell cell in InterestFilters.Closing(unit, candidates, enemy))
        {
            if (HexRange.Distance(unit, cell) is not { } distance)
            {
                continue;
            }

            if (distance < bestDistance || distance == bestDistance && best is { } held && cell < held)
            {
                best = cell;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>Picks the enemy home hex to march toward when no enemy is in view.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>nearestEnemyHomeMarchHex</c>: the nearest home hex the unit could stand on, skipping hexes it has explored when it is already inside the home.</para>
    /// <para>When to use: By <see cref="Suggest"/>.</para>
    /// <para>Expected outcome: The hex, or null when no home hex qualifies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="homes">The home hexes of the other active sides.</param>
    private static HexCell? BlindHomeHex(CommanderView view, MatchUnit unit, HashSet<HexCell> homes)
    {
        view.Map.Hexes.TryGetValue(unit.Cell, out StrategicHex? start);
        if (homes.Count == 0 || unit.Type != UnitType.Naval && start is null)
        {
            return null;
        }

        bool inside = homes.Contains(unit.Cell);
        HexCell? best = null;
        int bestDistance = int.MaxValue;
        foreach (HexCell cell in homes)
        {
            if (cell == unit.Cell || inside && view.Perspective.Explored.Contains(cell) || !view.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) || !Passable(unit.Type, hex, start))
            {
                continue;
            }

            if (HexRange.Distance(unit.Cell, cell) is not { } distance)
            {
                continue;
            }

            if (distance < bestDistance || distance == bestDistance && best is { } held && cell < held)
            {
                best = cell;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>Reports whether a unit could stand on a home hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>blindHomeHexIsPassable</c>: a ship needs water or coast, and a land unit needs a hex that shares a land mass with its own, with less water than the land limit.</para>
    /// <para>When to use: By <see cref="BlindHomeHex"/>.</para>
    /// <para>Expected outcome: True when the hex qualifies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit's type.</param>
    /// <param name="hex">The candidate hex.</param>
    /// <param name="origin">The unit's own hex, or null for a ship.</param>
    private static bool Passable(UnitType type, StrategicHex hex, StrategicHex? origin)
    {
        if (type == UnitType.Naval)
        {
            return hex.Terrain is TerrainKind.Water or TerrainKind.Coastal;
        }

        if (origin is null || hex.LandMass.ContinentIds.IsEmpty && hex.LandMass.IslandIds.IsEmpty)
        {
            return false;
        }

        bool shares = origin.LandMass.ContinentIds.Intersect(hex.LandMass.ContinentIds).Any() || origin.LandMass.IslandIds.Intersect(hex.LandMass.IslandIds).Any();
        return shares && hex.LandMass.WaterPercent < LandWaterLimit;
    }
}
