using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>Plans the routes of one owner's orders.</summary>
/// <remarks>
/// <para>Purpose: Holds what the owner may know and the ground it moves on, once, so many orders share them. Enemy units are the other owners' units in the owner's own view, so a hidden unit can change neither a route nor a refusal. The same holds for a seaport that was destroyed where the owner has never been.</para>
/// <para>When to use: By assignment, refresh and the generation of moves.</para>
/// <para>Expected outcome: An object that lives for one pass over an owner's orders.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class OrderRoutes
{
    /// <summary>How far each unit may move this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Routes use the range of the unit's own hex and turn, which weather may shorten.</para>
    /// <para>When to use: By <see cref="Plan"/>.</para>
    /// <para>Expected outcome: The pace of the state the routes are made for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MovementPace _pace;

    /// <summary>The ground that routes are planned on.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the seaports the owner may know, so a route cannot tell a seat that a seaport in an unexplored hex was destroyed.</para>
    /// <para>When to use: By <see cref="Plan"/>.</para>
    /// <para>Expected outcome: The current counts where the seat has explored or controls, and the printed counts elsewhere. Neutral has the current counts everywhere.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MovementGround _ground;

    /// <summary>The units that the owner may know of.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a hidden unit out of every route, pursuit and automatic shot.</para>
    /// <para>When to use: By <see cref="Find"/> and <see cref="Others"/>.</para>
    /// <para>Expected outcome: The units of the seat's view, or every unit for Neutral.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ImmutableArray<MatchUnit> _visible;

    /// <summary>The owner whose orders are followed.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the owner's units from the others.</para>
    /// <para>When to use: By <see cref="Others"/>.</para>
    /// <para>Expected outcome: A seat or Neutral.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Owner _owner;

    /// <summary>The hexes with a known unit of another owner.</summary>
    /// <remarks>
    /// <para>Purpose: A route that avoids enemies goes around them.</para>
    /// <para>When to use: By <see cref="Plan"/>.</para>
    /// <para>Expected outcome: The hexes, or none for Neutral with fog on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ImmutableHashSet<HexCell> _enemyCells;

    /// <summary>Makes the routes of an owner.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the owner's perspective for a seat. Neutral has none: with fog on it avoids nothing, as in the reference, and with fog off it sees every unit.</para>
    /// <para>When to use: When a pass over an owner's orders starts.</para>
    /// <para>Expected outcome: The routes object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="owner">The owner.</param>
    public OrderRoutes(GameMap map, MatchState state, Owner owner)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        SeatPerspective? view = owner.Seat is { } seat ? SeatPerspective.For(map, state, seat) : null;
        _ground = new MovementGround(map, view?.KnownDamage() ?? state.Infrastructure);
        _pace = MovementPace.Of(map, state);
        _owner = owner;
        _visible = view?.Units ?? state.Units;
        _enemyCells = owner.Seat is null && state.Settings.FogOfWar ? [] : [.. _visible.Where(unit => unit.Owner != owner).Select(unit => unit.Cell)];
    }

    /// <summary>Finds a unit that the owner can see.</summary>
    /// <remarks>
    /// <para>Purpose: Includes the owner's own units.</para>
    /// <para>When to use: When an order names a unit.</para>
    /// <para>Expected outcome: The unit, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The unit ID.</param>
    public MatchUnit? Find(UnitId id) => _visible.FirstOrDefault(unit => unit.Id == id);

    /// <summary>Lists the units of other owners that the owner can see.</summary>
    /// <remarks>
    /// <para>Purpose: These are the enemies of every rule that reads the surroundings of a unit.</para>
    /// <para>When to use: By patrol contact.</para>
    /// <para>Expected outcome: The units in state order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IEnumerable<MatchUnit> Others => _visible.Where(unit => unit.Owner != _owner);

    /// <summary>Plans a route for a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Avoids the cells of enemies the owner sees when asked, except the cell of the unit itself.</para>
    /// <para>When to use: When an order needs a route.</para>
    /// <para>Expected outcome: The result of the planner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="destination">The destination.</param>
    /// <param name="avoidEnemies">Whether to go around enemies.</param>
    public RouteResult Plan(MatchUnit unit, HexCell destination, bool avoidEnemies)
    {
        var request = new RouteRequest(unit.Type, unit.Cell, destination) { Range = _pace.RangeOf(unit) };
        return RoutePlanner.Plan(_ground, avoidEnemies ? request with { Avoided = _enemyCells.Remove(unit.Cell) } : request);
    }

    /// <summary>Puts a planned route into an order.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the route's turn ends and next move, and counts the turns that remain.</para>
    /// <para>When to use: When an order is assigned, refreshed or followed.</para>
    /// <para>Expected outcome: The order with its route set. An empty route clears them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The order.</param>
    /// <param name="route">The planned route.</param>
    /// <param name="turnsRemaining">The turns left.</param>
    public static StandingOrder WithRoute(StandingOrder order, Route route, int turnsRemaining) =>
        order with { TurnEnds = route.TurnEnds, RouteSegments = route.Segments, NextMove = route.Turns == 0 ? null : route.NextMove, TurnsRemaining = turnsRemaining };

    /// <summary>Clears the route of an order.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves no next move and no turns.</para>
    /// <para>When to use: When an order has nothing left to walk.</para>
    /// <para>Expected outcome: The order with no route.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The order.</param>
    public static StandingOrder WithoutRoute(StandingOrder order) => order with { TurnEnds = [], RouteSegments = [], NextMove = null, TurnsRemaining = 0 };
}
