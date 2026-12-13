using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Movement;

/// <summary>Finds the hexes that each owner crossed this turn.</summary>
/// <remarks>
/// <para>Purpose: Takes the cells of the straight path from where each moving unit stands to where it goes, and groups them by owner. A seat counts infantry, armor and naval units. Neutral counts only infantry and armor.</para>
/// <para>When to use: By control and by fog, once moves are decided.</para>
/// <para>Expected outcome: The hexes of each owner that crossed any, as the reference has it. A cell that is not on the map is left out, because a straight path on a regional map can leave it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class Traversal
{
    /// <summary>Lists the hexes crossed by each owner.</summary>
    /// <remarks>
    /// <para>Purpose: When no path is found between the two hexes, both ends count. An owner with no entry crossed nothing.</para>
    /// <para>When to use: By the turn, before control and intel are refreshed.</para>
    /// <para>Expected outcome: A dictionary with an entry for every owner that has a unit that moved, even when the unit crossed no hex of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapCells">The cells of the loaded map.</param>
    /// <param name="units">The units before they move.</param>
    /// <param name="moves">The moves, in order.</param>
    public static IReadOnlyDictionary<Owner, ImmutableSortedSet<HexCell>> Collect(IReadOnlySet<HexCell> mapCells, IEnumerable<MatchUnit> units, IEnumerable<UnitMove> moves)
    {
        ArgumentNullException.ThrowIfNull(mapCells);
        ArgumentNullException.ThrowIfNull(units);
        ArgumentNullException.ThrowIfNull(moves);
        GameLog.Debug("Collecting the hexes that moves cross");
        Dictionary<UnitId, MatchUnit> byId = units.ToDictionary(unit => unit.Id);
        Dictionary<Owner, ImmutableSortedSet<HexCell>.Builder> crossed = [];
        foreach (UnitMove move in moves)
        {
            if (!byId.TryGetValue(move.Unit, out MatchUnit? unit) || !Counts(unit))
            {
                continue;
            }

            if (!crossed.TryGetValue(unit.Owner, out ImmutableSortedSet<HexCell>.Builder? cells))
            {
                cells = ImmutableSortedSet.CreateBuilder<HexCell>();
                crossed[unit.Owner] = cells;
            }

            ImmutableArray<HexCell> path = HexRange.Path(unit.Cell, move.To) is { } found ? found : [unit.Cell, move.To];
            cells.UnionWith(path.Where(mapCells.Contains));
        }

        return crossed.ToDictionary(pair => pair.Key, pair => pair.Value.ToImmutable());
    }

    /// <summary>Tells whether a unit takes hexes by crossing them.</summary>
    /// <remarks>
    /// <para>Purpose: A seat's infantry, armor and naval units do. Neutral's infantry and armor do.</para>
    /// <para>When to use: By Collect.</para>
    /// <para>Expected outcome: True when the unit's path counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    internal static bool Counts(MatchUnit unit) =>
        unit.Type is UnitType.Infantry or UnitType.Armor || (unit.Type is UnitType.Naval && unit.Owner.Seat is not null);
}
