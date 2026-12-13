using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Fog;

/// <summary>What a seat can see right now.</summary>
/// <remarks>
/// <para>Purpose: Works out the hexes that a seat's own units and its home region show it.</para>
/// <para>When to use: At the start of each turn, when intel is refreshed, and when a view is built.</para>
/// <para>Expected outcome: The hexes in sight, without the memory of earlier turns.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SeatSight
{
    /// <summary>Gives the vision range of a unit type.</summary>
    /// <remarks>
    /// <para>Purpose: Infantry see 1 hex, armor and ships 2, aircraft 3 and missiles only their own hex.</para>
    /// <para>When to use: By VisibleHexes.</para>
    /// <para>Expected outcome: The range in hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    internal static int RangeOf(UnitType type) =>
        type switch
        {
            UnitType.Infantry => 1,
            UnitType.Armor or UnitType.Naval => 2,
            UnitType.Air => 3,
            _ => 0,
        };

    /// <summary>Lists every map hex that a seat sees now.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the hexes within vision range of each of the seat's units, and adds the hexes that the home region rules always show: the seat's own home and the hexes where homes meet. All seats' homes count for the meeting hexes, a knocked-out seat's included.</para>
    /// <para>When to use: When intel is refreshed and when a seat's view is built.</para>
    /// <para>Expected outcome: A sorted set of hexes on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The seat.</param>
    public static ImmutableSortedSet<HexCell> VisibleHexes(GameMap map, MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Working out what {0} sees", seat);
        ImmutableSortedSet<HexCell>.Builder visible = ImmutableSortedSet.CreateBuilder<HexCell>();
        foreach (MatchUnit unit in state.Units.Where(unit => unit.Owner.Seat == seat))
        {
            foreach (HexCell cell in HexGrid.DiskCells(unit.Cell, RangeOf(unit.Type)))
            {
                if (map.Hexes.ContainsKey(cell))
                {
                    visible.Add(cell);
                }
            }
        }

        visible.UnionWith(AlwaysVisible(map, state, seat));
        return visible.ToImmutable();
    }

    /// <summary>Lists the hexes that the home region rules always show a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's own home hexes and every hex that two or more homes share, counted over all seats of the match.</para>
    /// <para>When to use: By VisibleHexes and by the seat perspective.</para>
    /// <para>Expected outcome: A sorted set of hexes on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The seat.</param>
    internal static ImmutableSortedSet<HexCell> AlwaysVisible(GameMap map, MatchState state, SeatId seat)
    {
        Dictionary<HexCell, int> homesPerHex = [];
        foreach (MatchSeat other in state.Seats)
        {
            foreach (HexCell cell in other.Home.Hexes.Distinct())
            {
                homesPerHex[cell] = homesPerHex.GetValueOrDefault(cell) + 1;
            }
        }

        IEnumerable<HexCell> own = state.Seats.Where(candidate => candidate.Id == seat).SelectMany(candidate => candidate.Home.Hexes);
        return [.. own.Concat(homesPerHex.Where(pair => pair.Value >= 2).Select(pair => pair.Key)).Where(map.Hexes.ContainsKey)];
    }
}
