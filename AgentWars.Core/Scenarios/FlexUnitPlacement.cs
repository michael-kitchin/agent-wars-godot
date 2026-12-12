using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Units;

namespace AgentWars.Core.Scenarios;

/// <summary>Chooses the extra unit that each seat gets after its baseline units.</summary>
/// <remarks>
/// <para>Purpose: Takes the first of air, armor, infantry and naval that has a candidate and room under the cap.</para>
/// <para>When to use: By <see cref="OpeningPlacement"/>.</para>
/// <para>Expected outcome: One unit, or none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class FlexUnitPlacement
{
    /// <summary>Chooses the extra unit of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Tries air on a home airport, then armor, infantry and naval, in that order. Candidates go by latitude, longitude and cell, and the first hex that no unit is on is taken, or the first of all when every hex is used.</para>
    /// <para>When to use: Once for each seat.</para>
    /// <para>Expected outcome: The unit, or null when no type has a candidate and room.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="home">The seat's home hexes that are on the map, in cell order.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="used">The hexes that any seat's unit stands on so far.</param>
    /// <param name="planned">The seat's baseline units after giving one up.</param>
    /// <param name="caps">The caps of the match size.</param>
    public static PlannedUnit? Choose(IReadOnlyList<SpawnCandidate> home, GameMap map, IReadOnlySet<HexCell> used, IReadOnlyList<PlannedUnit> planned, UnitCaps caps)
    {
        GameLog.Debug("Choosing the extra unit among {0} home hexes", home.Count);
        bool HasRoom(UnitType type) => planned.Count(unit => unit.Type == type) + 1 <= caps.For(type);

        List<SpawnCandidate> airports = [.. Sorted(home.Where(candidate => map.Hexes[candidate.Cell].Infrastructure.Airports > 0))];
        List<SpawnCandidate> land = [.. Sorted(home.Where(candidate => candidate.IsLand))];
        List<SpawnCandidate> naval = [.. Sorted(home.Where(candidate => candidate.IsNaval))];
        (UnitType Type, List<SpawnCandidate> Candidates)[] order =
            [(UnitType.Air, airports), (UnitType.Armor, land), (UnitType.Infantry, land), (UnitType.Naval, naval)];
        foreach ((UnitType type, List<SpawnCandidate> candidates) in order)
        {
            if (candidates.Count > 0 && HasRoom(type))
            {
                SpawnCandidate chosen = candidates.FirstOrDefault(candidate => !used.Contains(candidate.Cell)) ?? candidates[0];
                return new PlannedUnit(type, chosen.Cell);
            }
        }

        GameLog.Debug("No extra unit fits");
        return null;
    }

    /// <summary>Orders candidates by latitude, longitude and cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's order for the extra unit.</para>
    /// <para>When to use: By <see cref="Choose"/>.</para>
    /// <para>Expected outcome: The sorted candidates.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="candidates">The candidates.</param>
    private static IOrderedEnumerable<SpawnCandidate> Sorted(IEnumerable<SpawnCandidate> candidates) =>
        candidates.OrderBy(candidate => candidate.Center.Latitude).ThenBy(candidate => candidate.Center.Longitude).ThenBy(candidate => candidate.Cell);
}
