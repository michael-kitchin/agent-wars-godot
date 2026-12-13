using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Movement;

/// <summary>A request for a route.</summary>
/// <remarks>
/// <para>Purpose: Names the unit type, where it stands, where it should go and which hexes to go around.</para>
/// <para>When to use: Make one for each route to plan.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Type">The unit type.</param>
/// <param name="Origin">The hex where the unit stands.</param>
/// <param name="Destination">The hex it should reach.</param>
public sealed record RouteRequest(UnitType Type, HexCell Origin, HexCell Destination)
{
    /// <summary>The hexes to go around, such as those with enemy units.</summary>
    /// <remarks>
    /// <para>Purpose: A land route that cannot go around them is planned again without avoiding any, and says so.</para>
    /// <para>When to use: Leave it empty to avoid nothing. The origin and the destination are never avoided.</para>
    /// <para>Expected outcome: Empty by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableHashSet<HexCell> Avoided { get; init; } = [];

    /// <summary>The hexes the unit may move in one turn.</summary>
    /// <remarks>
    /// <para>Purpose: The reference computes it once from the weather at the route's origin on the current turn, and uses it for every turn of the route.</para>
    /// <para>When to use: Take it from <see cref="MovementPace.RangeOf(UnitType, HexCell, HexCell?)"/>, or pass <see cref="OneTurnMoves.RangeOf"/> for the printed range.</para>
    /// <para>Expected outcome: A non-negative number of hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Range { get; init; }
}

/// <summary>A planned route.</summary>
/// <remarks>
/// <para>Purpose: Holds the hexes from the origin to the destination, where each turn ends and the warnings.</para>
/// <para>When to use: Read from <see cref="RouteResult"/>.</para>
/// <para>Expected outcome: An immutable value. An empty <see cref="Cells"/> means the unit is already at the destination.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Destination">The destination, which can differ from the one asked for when a ship was sent toward water.</param>
/// <param name="Cells">The whole path, origin first, or empty when the unit is already there.</param>
/// <param name="TurnEnds">The hex where each turn ends.</param>
/// <param name="Warnings">What the planner changed or could not avoid.</param>
public sealed record Route(HexCell Destination, ImmutableArray<HexCell> Cells, ImmutableArray<HexCell> TurnEnds, ImmutableArray<string> Warnings)
{
    /// <summary>The number of turns the route takes.</summary>
    /// <remarks>
    /// <para>Purpose: One turn for each turn end.</para>
    /// <para>When to use: To estimate how long a march takes.</para>
    /// <para>Expected outcome: 0 when the unit is already there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Turns => TurnEnds.Length;

    /// <summary>The hex where the first turn ends.</summary>
    /// <remarks>
    /// <para>Purpose: Where the unit goes this turn.</para>
    /// <para>When to use: To give the move order for a march.</para>
    /// <para>Expected outcome: The first turn end, or the destination of an empty route.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell NextMove => TurnEnds.IsEmpty ? Destination : TurnEnds[0];
}

/// <summary>The outcome of route planning.</summary>
/// <remarks>
/// <para>Purpose: Holds a route, or the reason that there is none.</para>
/// <para>When to use: Returned by <see cref="RoutePlanner.Plan"/>.</para>
/// <para>Expected outcome: Exactly one of the two is set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Route">The route, or null when none exists.</param>
/// <param name="Problem">The reason, or null when a route exists.</param>
public sealed record RouteResult(Route? Route, string? Problem);
