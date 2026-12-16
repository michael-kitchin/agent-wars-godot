using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Losses;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings;

/// <summary>What the commander of one seat is shown of the match.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>getGameStateForPlayer</c> as the consultation calls it (with terrain unmasked). With fog on, the units are the seat's own and those on hexes it sees, the contacts are the rows of its <c>player_unit_intel</c> table, and a hex's controller and fortifications are known only where the seat has explored or controls. With fog off, everything is known and every other unit is a current contact. A briefing, a tool and an order check read the match through this view and never straight from <see cref="MatchState.Units"/>, so that nothing the seat may not know reaches a model.</para>
/// <para>When to use: Once for each consultation, from the state as it stood when the consultation began.</para>
/// <para>Expected outcome: A value that does not change. Its units are in the order of the state.</para>
/// <para>Exceptions: None. The lift planner of the reference reads every unit on the map by design and does not use this view.</para>
/// </remarks>
/// <param name="Map">The loaded map.</param>
/// <param name="Perspective">The seat's perspective: the state, the seat, its units, the hexes in sight and the hexes it has explored.</param>
/// <param name="Codes">The hex codes of the map.</param>
/// <param name="Contacts">The units of other sides that the seat knows of, current or stale. With fog on, in the order of the unit ID's text, as the reference's query sorts them. With fog off, in the order of the state.</param>
/// <param name="StaleHexes">The explored hexes that are not in sight now, in the order of the map.</param>
public sealed record CommanderView(GameMap Map, SeatPerspective Perspective, MapCodes Codes, ImmutableArray<UnitIntel> Contacts, ImmutableArray<HexCell> StaleHexes)
{
    /// <summary>The seat.</summary>
    /// <remarks>
    /// <para>Purpose: Short for the perspective's seat.</para>
    /// <para>When to use: Wherever the commander's own side is named.</para>
    /// <para>Expected outcome: The seat the view was made for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId Seat => Perspective.Seat;

    /// <summary>The match state the view was made from.</summary>
    /// <remarks>
    /// <para>Purpose: Short for the perspective's state. Read only what the seat may know from it, through the members of this view.</para>
    /// <para>When to use: For the seat's own queues, credits and orders, and for the date.</para>
    /// <para>Expected outcome: The state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchState State => Perspective.State;

    /// <summary>The loss notes of the tactical battles of this seat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference reads the strategic loss rows that carry a battle id next to the turn rows when it builds the notes and records of a seat.</para>
    /// <para>When to use: Where the briefings build the recent turns and the side records.</para>
    /// <para>Expected outcome: One row for each battle of the seat, with no battle id. Empty until a battle destroys a parent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<BattleLossRow> BattleRows => [.. State.Seats.First(seat => seat.Id == Seat).Memory.BattleLosses.Select(entry => entry.Row)];

    /// <summary>The units the seat can see, its own included.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's filtered <c>units</c>.</para>
    /// <para>When to use: For every list of units in a briefing or a tool answer.</para>
    /// <para>Expected outcome: In the order of the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<MatchUnit> Units => Perspective.Units;

    /// <summary>Makes the view of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the fog rules once, in one place.</para>
    /// <para>When to use: When a consultation begins.</para>
    /// <para>Expected outcome: The seat's view.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the map or the state is null.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The seat.</param>
    public static CommanderView For(GameMap map, MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Making the commander's view of {0}", seat);
        SeatPerspective perspective = SeatPerspective.For(map, state, seat);
        ImmutableArray<UnitIntel> contacts = state.Settings.FogOfWar
            ? [.. state.Seats.First(candidate => candidate.Id == seat).Intel.Units.Values.OrderBy(intel => intel.Unit.ToString(), StringComparer.Ordinal)]
            : [.. state.Units.Where(unit => unit.Owner.Seat != seat).Select(unit => new UnitIntel(unit.Id, unit.Owner, unit.Cell, true, state.TurnNumber, state.TurnNumber + IntelRefresh.StaleTurns))];
        FrozenSet<HexCell> sight = perspective.Visible;
        ImmutableArray<HexCell> stale = state.Settings.FogOfWar ? [.. map.Hexes.Keys.Where(cell => perspective.Explored.Contains(cell) && !sight.Contains(cell))] : [];
        return new CommanderView(map, perspective, MapCodes.For(map), contacts, stale);
    }

    /// <summary>Makes the view the engine uses between turns.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the view of a seat with every unit of the match in it. The reference's operation flow reads all units when it steps the operations of a seat, where a consultation reads only the units the seat sees, and the campaign plan follows that difference.</para>
    /// <para>When to use: When the turn flow advances the operations of a seat.</para>
    /// <para>Expected outcome: The seat's view with the units of the whole match.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the map or the state is null.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The seat.</param>
    public static CommanderView ForEngine(GameMap map, MatchState state, SeatId seat)
    {
        CommanderView view = For(map, state, seat);
        return view with { Perspective = view.Perspective with { Units = state.Units } };
    }

    /// <summary>Tells who controls a hex, when the seat knows.</summary>
    /// <remarks>
    /// <para>Purpose: A seat knows the controller of the hexes it has explored or controls, and of every hex of a home region.</para>
    /// <para>When to use: For every controller that a briefing or a tool shows.</para>
    /// <para>Expected outcome: The controller, <see cref="Owner.Neutral"/> for a hex nobody controls, or null when the seat does not know.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public Owner? KnownController(HexCell cell) => Perspective.KnowsController(cell) ? State.Control.GetValueOrDefault(cell) : null;

    /// <summary>Gives the infrastructure of a hex as the seat knows it.</summary>
    /// <remarks>
    /// <para>Purpose: Current counts where the seat has explored or controls the hex, and the printed counts elsewhere.</para>
    /// <para>When to use: For every city, airport and seaport count that a briefing or a tool shows.</para>
    /// <para>Expected outcome: The counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public HexInfrastructure KnownInfrastructure(HexCell cell) => Perspective.KnownInfrastructure(Map, cell);
}
