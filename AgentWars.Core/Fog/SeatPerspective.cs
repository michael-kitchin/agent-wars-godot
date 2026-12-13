using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Fog;

/// <summary>What one seat knows of the match.</summary>
/// <remarks>
/// <para>Purpose: Gives every rule that must not use hidden facts the state, the seat, the units the seat can see, the hexes in sight and the hexes it has explored. With fog off all of these hold everything.</para>
/// <para>When to use: By routes, standing orders and views, in place of the whole state.</para>
/// <para>Expected outcome: A value that is built once for a seat and a state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The match state.</param>
/// <param name="Seat">The seat.</param>
/// <param name="Units">The seat's own units and those on visible hexes, in the order of the state.</param>
/// <param name="Visible">The hexes in sight now.</param>
/// <param name="Explored">The hexes the seat has intel on, and the hexes the home region rules always show.</param>
public sealed record SeatPerspective(MatchState State, SeatId Seat, ImmutableArray<MatchUnit> Units, FrozenSet<HexCell> Visible, FrozenSet<HexCell> Explored)
{
    /// <summary>Builds the perspective of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: With fog on, sees what the seat's units and home show it now, and what it has intel on. With fog off, everything.</para>
    /// <para>When to use: Whenever a rule or a view needs to know what a seat knows.</para>
    /// <para>Expected outcome: The seat's perspective.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The seat.</param>
    public static SeatPerspective For(GameMap map, MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Building the perspective of {0}", seat);
        if (!state.Settings.FogOfWar)
        {
            FrozenSet<HexCell> all = map.Hexes.Keys.ToFrozenSet();
            return new SeatPerspective(state, seat, state.Units, all, all);
        }

        FrozenSet<HexCell> visible = SeatSight.VisibleHexes(map, state, seat).ToFrozenSet();
        MatchSeat own = state.Seats.First(candidate => candidate.Id == seat);
        FrozenSet<HexCell> explored = own.Intel.Hexes.Keys.Concat(SeatSight.AlwaysVisible(map, state, seat)).ToFrozenSet();
        return new SeatPerspective(state, seat, [.. state.Units.Where(unit => unit.Owner.Seat == seat || visible.Contains(unit.Cell))], visible, explored);
    }

    /// <summary>Tells whether the seat knows the fortifications of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The seat knows when it has explored the hex or controls it.</para>
    /// <para>When to use: By views and by refusals, so the rule is in one place.</para>
    /// <para>Expected outcome: True when the fortifications of the hex are known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public bool KnowsFortifications(HexCell cell) => Explored.Contains(cell) || State.Control.GetValueOrDefault(cell) == Owner.Of(Seat);

    /// <summary>Lists the current infrastructure counts of the hexes that the seat may know.</summary>
    /// <remarks>
    /// <para>Purpose: The same rule as <see cref="KnownInfrastructure"/> for a whole map, for a rule that takes every hex at once, such as route planning.</para>
    /// <para>When to use: As the infrastructure of the ground a seat's routes are planned on, which falls back to the printed counts for a hex that is not listed.</para>
    /// <para>Expected outcome: The counts of the state without the hexes the seat has neither explored nor controls. With fog off, every hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyDictionary<HexCell, HexInfrastructure> KnownDamage()
    {
        GameLog.Trace("Listing the infrastructure {0} knows", Seat);
        return State.Settings.FogOfWar ? State.Infrastructure.Where(pair => KnowsFortifications(pair.Key)).ToFrozenDictionary() : State.Infrastructure;
    }

    /// <summary>Gives the infrastructure counts of a hex that the seat may know.</summary>
    /// <remarks>
    /// <para>Purpose: A seat knows the current counts of hexes it controls or has explored, and only the printed counts of the rest, so a refusal cannot tell it that an unseen airport was bombed.</para>
    /// <para>When to use: When an order check judges a city, airport or seaport that the seat cannot see.</para>
    /// <para>Expected outcome: The current counts, or the map's printed counts, or none for a hex that is not on the map.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the map is null.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="cell">The hex.</param>
    public HexInfrastructure KnownInfrastructure(GameMap map, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(map);
        return KnowsFortifications(cell) ? State.Infrastructure.GetValueOrDefault(cell) : map.Hexes.TryGetValue(cell, out StrategicHex? hex) ? hex.Infrastructure : default;
    }

    /// <summary>Tells whether the seat knows who controls a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The seat knows when it has explored the hex or controls it, and every hex of any seat's home region is known too.</para>
    /// <para>When to use: By views and by refusals, so the rule is in one place.</para>
    /// <para>Expected outcome: True when the controller of the hex is known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public bool KnowsController(HexCell cell) => KnowsFortifications(cell) || State.Seats.Any(seat => seat.Home.Hexes.Contains(cell));
}
