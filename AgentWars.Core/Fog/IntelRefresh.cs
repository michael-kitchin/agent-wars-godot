using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Fog;

/// <summary>Updates what every seat remembers.</summary>
/// <remarks>
/// <para>Purpose: Marks the hexes that each seat sees or crossed, records the units it sees on them, and drops or ages the units it no longer sees. This is the port of the reference's fog refresh, run for every seat that is still in.</para>
/// <para>When to use: When a match starts and after every turn is resolved.</para>
/// <para>Expected outcome: A state whose seats hold the new intel, or with no intel at all when fog is off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class IntelRefresh
{
    /// <summary>Turns that a unit sighting stays on the map after the unit is no longer seen.</summary>
    internal const int StaleTurns = 2;

    /// <summary>Refreshes the intel of every seat.</summary>
    /// <remarks>
    /// <para>Purpose: With fog off, removes all intel. With fog on, for each seat that is still in, marks seen and crossed hexes, sets which hexes are visible now, writes current intel for units of other owners on visible hexes, and then removes or ages the other sightings.</para>
    /// <para>When to use: At the end of match setup and of each turn.</para>
    /// <para>Expected outcome: The state with each active seat's intel changed. A hex that was only crossed is explored with this turn as its last turn, and is not visible.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state, with its current turn number.</param>
    /// <param name="traversed">The hexes that each owner crossed this turn, with no entry for an owner that crossed none.</param>
    public static MatchState Apply(GameMap map, MatchState state, IReadOnlyDictionary<Owner, ImmutableSortedSet<HexCell>> traversed)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(traversed);
        GameLog.Debug("Refreshing intel for turn {0}", state.TurnNumber);
        if (!state.Settings.FogOfWar)
        {
            return state with { Seats = [.. state.Seats.Select(seat => seat with { Intel = SeatIntel.Empty })] };
        }

        return state with
        {
            Seats = [.. state.Seats.Select(seat => seat.IsActive ? seat with { Intel = Refresh(map, state, seat, traversed.GetValueOrDefault(Owner.Of(seat.Id))) } : seat)],
        };
    }

    /// <summary>Lists the enemy units that a seat sees now and had no intel on.</summary>
    /// <remarks>
    /// <para>Purpose: The reference stores these as the seat's new contacts when it refreshes the fog, and a commander's briefing names them.</para>
    /// <para>When to use: Before <see cref="Apply"/> replaces the seat's intel.</para>
    /// <para>Expected outcome: The units on visible hexes, in the order of the state's units, that the seat's intel does not list. Empty when fog of war is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state whose intel has not been refreshed.</param>
    /// <param name="seat">The seat.</param>
    internal static ImmutableArray<UnitId> NewContacts(GameMap map, MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        if (!state.Settings.FogOfWar)
        {
            return [];
        }

        ImmutableSortedSet<HexCell> visible = SeatSight.VisibleHexes(map, state, seat);
        SeatIntel known = state.Seats.First(row => row.Id == seat).Intel;
        return [.. state.Units.Where(unit => unit.Owner.Seat != seat && visible.Contains(unit.Cell) && !known.Units.ContainsKey(unit.Id)).Select(unit => unit.Id)];
    }

    /// <summary>Refreshes the intel of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Does the hex part and then the unit part, from what the seat saw before.</para>
    /// <para>When to use: By Apply.</para>
    /// <para>Expected outcome: The seat's new intel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="crossed">The hexes that the seat crossed this turn, or null.</param>
    private static SeatIntel Refresh(GameMap map, MatchState state, MatchSeat seat, ImmutableSortedSet<HexCell>? crossed)
    {
        ImmutableSortedSet<HexCell> visible = SeatSight.VisibleHexes(map, state, seat.Id);
        ImmutableSortedDictionary<HexCell, HexIntel> hexes = RefreshHexes(map, state, seat, visible, crossed);
        return new SeatIntel(hexes, RefreshUnits(state, seat, visible));
    }

    /// <summary>Works out the hex intel of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Everything the seat sees or crossed is seen this turn. Then each remembered hex is visible only when it is in sight now, and keeps its last turn otherwise.</para>
    /// <para>When to use: By Refresh.</para>
    /// <para>Expected outcome: One entry for each hex the seat has ever explored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="visible">The hexes in sight now.</param>
    /// <param name="crossed">The hexes that the seat crossed this turn, or null.</param>
    private static ImmutableSortedDictionary<HexCell, HexIntel> RefreshHexes(GameMap map, MatchState state, MatchSeat seat, ImmutableSortedSet<HexCell> visible, ImmutableSortedSet<HexCell>? crossed)
    {
        Dictionary<HexCell, HexIntel> hexes = seat.Intel.Hexes.ToDictionary(pair => pair.Key, pair => pair.Value);
        IEnumerable<HexCell> seen = state.Units.Where(unit => unit.Owner.Seat == seat.Id).Select(unit => unit.Cell)
            .Concat(crossed ?? []).Concat(visible).Where(map.Hexes.ContainsKey);
        foreach (HexCell cell in seen)
        {
            hexes[cell] = new HexIntel(true, state.TurnNumber);
        }

        foreach ((HexCell cell, HexIntel intel) in hexes.ToArray())
        {
            hexes[cell] = visible.Contains(cell) ? new HexIntel(true, state.TurnNumber) : intel with { IsVisible = false };
        }

        return hexes.ToImmutableSortedDictionary();
    }

    /// <summary>Works out the unit intel of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Writes current intel for every unit of another owner on a visible hex. Then removes an older sighting when its hex now holds a unit seen this turn, when its hex is in sight and the unit is not there, or when it is past its stale turn, and marks the rest stale.</para>
    /// <para>When to use: By Refresh.</para>
    /// <para>Expected outcome: The seat's sightings of units of other owners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="visible">The hexes in sight now.</param>
    private static ImmutableSortedDictionary<UnitId, UnitIntel> RefreshUnits(MatchState state, MatchSeat seat, ImmutableSortedSet<HexCell> visible)
    {
        int turn = state.TurnNumber;
        Dictionary<UnitId, MatchUnit> others = state.Units.Where(unit => unit.Owner.Seat != seat.Id).ToDictionary(unit => unit.Id);
        Dictionary<UnitId, UnitIntel> units = seat.Intel.Units.ToDictionary(pair => pair.Key, pair => pair.Value);
        HashSet<HexCell> seenNowAt = [];
        foreach (MatchUnit other in others.Values.Where(unit => visible.Contains(unit.Cell)))
        {
            seenNowAt.Add(other.Cell);
            units[other.Id] = new UnitIntel(other.Id, other.Owner, other.Cell, true, turn, turn + StaleTurns);
        }

        foreach (UnitIntel old in units.Values.Where(old => !(others.TryGetValue(old.Unit, out MatchUnit? now) && visible.Contains(now.Cell))).ToArray())
        {
            if (seenNowAt.Contains(old.Cell)
                || (visible.Contains(old.Cell) && !(others.TryGetValue(old.Unit, out MatchUnit? there) && there.Cell == old.Cell))
                || turn > old.StaleUntilTurn)
            {
                units.Remove(old.Unit);
            }
            else
            {
                units[old.Unit] = old with { IsCurrent = false };
            }
        }

        return units.ToImmutableSortedDictionary();
    }
}
