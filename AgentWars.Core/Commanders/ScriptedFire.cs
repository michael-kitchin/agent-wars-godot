using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Commanders;

/// <summary>The scripted plan's fire: ranged attacks, air strikes and missile launches.</summary>
/// <remarks>
/// <para>Purpose: Lets the scripted seats fight so a scripted match has combat. It reads only the seat's own view and the map, and every row it gives is legal by construction, because the host refuses a human's whole Ready for one bad row.</para>
/// <para>When to use: By <see cref="ScriptedPlay.Plan"/>, which the scripted commander and the scripted human player share.</para>
/// <para>Expected outcome: At most one row for each unit, in the order of the view's own units.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ScriptedFire
{
    /// <summary>Plans the fire of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Armor and ships fire at the nearest visible unit of another owner within weapon range, the first on a tie. An air unit at its own intact airport strikes the nearest such unit within 3 hexes. A missile launches at the first hex in cell order within the map's missile range that the seat has explored, that another seat controls and that still has a city. A unit with a carrier does nothing.</para>
    /// <para>When to use: Once a turn for a seat that is planning.</para>
    /// <para>Expected outcome: An order set with ranged attacks, air strikes and missile launches only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="map">The map being played.</param>
    public static OrderSet Plan(MatchView view, GameMap map)
    {
        GameLog.Debug("Planning the fire of {0} on turn {1}", view.Seat, view.TurnNumber);
        Owner viewer = Owner.Of(view.Seat);
        Dictionary<HexCell, HexInfrastructure> damaged = view.Damage.ToDictionary(row => row.Cell, row => row.Infrastructure);
        HashSet<HexCell> held = [.. view.Controllers.Where(control => control.Owner == viewer).Select(control => control.Cell)];
        List<RangedAttack> ranged = [];
        List<AirStrike> strikes = [];
        List<MissileLaunch> launches = [];
        foreach (OwnUnit unit in view.Own.Units.Where(candidate => candidate.Carrier is null))
        {
            switch (unit.Id.Type)
            {
                case UnitType.Armor or UnitType.Naval:
                    if (Nearest(view, unit.Cell, CombatValues.WeaponRange(unit.Id.Type)) is { } victim)
                    {
                        ranged.Add(new RangedAttack(unit.Id, victim));
                    }

                    break;
                case UnitType.Air when held.Contains(unit.Cell) && HasAirport(map, damaged, unit.Cell):
                    if (Nearest(view, unit.Cell, CombatValues.AirStrikeRange) is { } enemy)
                    {
                        strikes.Add(new AirStrike(unit.Id, enemy, StrikeTarget.Units));
                    }

                    break;
                case UnitType.Missile:
                    if (CityTarget(view, map, damaged, unit.Cell) is { } city)
                    {
                        launches.Add(new MissileLaunch(unit.Id, city));
                    }

                    break;
            }
        }

        return OrderSet.Empty with { RangedAttacks = [.. ranged], AirStrikes = [.. strikes], MissileLaunches = [.. launches] };
    }

    /// <summary>Finds the hex of the nearest unit of another owner within a range.</summary>
    /// <remarks>
    /// <para>Purpose: Targets only what the view shows, so the target has an enemy unit and the order is legal.</para>
    /// <para>When to use: For armor, ships and air units.</para>
    /// <para>Expected outcome: The hex of the first nearest unit in the view's order, or null when none is within range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="from">The firing unit's hex.</param>
    /// <param name="range">The weapon range in hexes.</param>
    private static HexCell? Nearest(MatchView view, HexCell from, int range)
    {
        (SeenUnit Unit, int Distance)? best = null;
        foreach (SeenUnit seen in view.OtherUnits)
        {
            if (HexRange.Distance(from, seen.Cell) is int distance && distance <= range && distance >= 1 && (best is null || distance < best.Value.Distance))
            {
                best = (seen, distance);
            }
        }

        return best?.Unit.Cell;
    }

    /// <summary>Tells whether a hex has an airport now.</summary>
    /// <remarks>
    /// <para>Purpose: The current counts of a damaged hex come before the printed ones.</para>
    /// <para>When to use: For an air unit's base and a missile's target.</para>
    /// <para>Expected outcome: True when the hex has at least one airport and is not a neutral border.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="damaged">The damaged hexes of the view.</param>
    /// <param name="cell">The hex.</param>
    private static bool HasAirport(GameMap map, Dictionary<HexCell, HexInfrastructure> damaged, HexCell cell) =>
        map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Role != HexRole.NeutralBorder && Counts(map, damaged, cell).Airports > 0;

    /// <summary>Gives the counts of a hex as the seat knows them.</summary>
    /// <remarks>
    /// <para>Purpose: Uses the view's damage first and the printed counts otherwise.</para>
    /// <para>When to use: For airports and cities.</para>
    /// <para>Expected outcome: The counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="damaged">The damaged hexes of the view.</param>
    /// <param name="cell">The hex.</param>
    private static HexInfrastructure Counts(GameMap map, Dictionary<HexCell, HexInfrastructure> damaged, HexCell cell) =>
        damaged.TryGetValue(cell, out HexInfrastructure counts) ? counts : map.Hexes.TryGetValue(cell, out StrategicHex? hex) ? hex.Infrastructure : default;

    /// <summary>Finds the first hex a missile may strike a city in.</summary>
    /// <remarks>
    /// <para>Purpose: The hex is in cell order within the missile range, explored by the seat (a row in the hex sightings, or any hex with fog off), controlled by another seat, and still has a city.</para>
    /// <para>When to use: For a missile.</para>
    /// <para>Expected outcome: The hex, or null when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="map">The map being played.</param>
    /// <param name="damaged">The damaged hexes of the view.</param>
    /// <param name="from">The missile's hex.</param>
    private static HexCell? CityTarget(MatchView view, GameMap map, Dictionary<HexCell, HexInfrastructure> damaged, HexCell from)
    {
        HashSet<HexCell> explored = [.. view.HexSightings.Select(row => row.Cell)];
        ImmutableSortedDictionary<HexCell, Owner> others = view.Controllers.Where(control => control.Owner.Seat is { } seat && seat != view.Seat).ToImmutableSortedDictionary(control => control.Cell, control => control.Owner);
        return HexGrid.Disk(from, map.Profile.Rules.MissileRangeHexes).Order()
            .Where(cell => others.ContainsKey(cell) && map.Hexes.ContainsKey(cell) && (!view.Settings.FogOfWar || explored.Contains(cell)) && Counts(map, damaged, cell).UrbanCells > 0)
            .Select(cell => (HexCell?)cell)
            .FirstOrDefault();
    }
}
