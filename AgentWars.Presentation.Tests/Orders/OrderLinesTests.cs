using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Orders;

namespace AgentWars.Presentation.Tests.Orders;

/// <summary>Tests how a march is split into its solid and dashed lines.</summary>
/// <remarks>
/// <para>Purpose: A march is solid to where this turn ends and dashed beyond, with the arrowhead on the last line only.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OrderLinesTests
{
    /// <summary>Makes a standing march over some hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the order the tests read.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A march with the given path and first turn end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The waypoints.</param>
    /// <param name="turnEnd">Where the first turn ends, or null.</param>
    private static StandingOrder March(ImmutableArray<HexCell> path, HexCell? turnEnd) => new()
    {
        Unit = new UnitId(new SideCode(SeatKind.Human, 1), UnitType.Infantry, 1),
        Owner = Owner.Of(new SeatId(1)),
        Type = StandingOrderType.March,
        Status = StandingOrderStatus.EnRoute,
        Origin = path[0],
        CreatedTurn = 1,
        Target = path[^1],
        TargetUnit = null,
        MaxDistance = null,
        AvoidsEnemies = false,
        Waypoints = path,
        WaypointIndex = 0,
        TurnEnds = turnEnd is { } end ? [end] : [],
        TurnsRemaining = 1,
        NextMove = null,
    };

    /// <summary>A march that ends this turn is one solid line with an arrow.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing is dashed when the whole march is covered this turn.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: One solid line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchCoveredThisTurnIsOneSolidLine()
    {
        ImmutableArray<HexCell> path = Path(4);
        ImmutableArray<OrderLineSpec> lines = OrderLines.March(path[0], March(path, path[^1]), preview: false);
        OrderLineSpec line = Assert.Single(lines);
        Assert.Equal(OrderLineStyle.MovementSolid, line.Style);
        Assert.True(line.Arrow);
    }

    /// <summary>A longer march is solid to the turn's end and dashed beyond.</summary>
    /// <remarks>
    /// <para>Purpose: The solid part and the dashed part share the hex where the turn ends, and only the dashed part has the arrow.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A solid line then a dashed one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALongerMarchIsSolidThenDashed()
    {
        ImmutableArray<HexCell> path = Path(5);
        ImmutableArray<OrderLineSpec> lines = OrderLines.March(path[0], March(path, path[2]), preview: true);
        Assert.Equal(2, lines.Length);
        Assert.Equal(OrderLineStyle.MovementSolid, lines[0].Style);
        Assert.False(lines[0].Arrow);
        Assert.Equal(path[2], lines[0].Hexes[^1]);
        Assert.Equal(OrderLineStyle.MovementDashed, lines[1].Style);
        Assert.Equal(path[2], lines[1].Hexes[0]);
        Assert.True(lines[1].Arrow);
        Assert.All(lines, line => Assert.True(line.Preview));
    }

    /// <summary>A march with no stored path still draws a line to its target.</summary>
    /// <remarks>
    /// <para>Purpose: The line falls back to the unit and its target.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: One line of two hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchWithoutAPathDrawsToItsTarget()
    {
        ImmutableArray<HexCell> path = Path(3);
        StandingOrder order = March(path, null) with { Waypoints = [] };
        OrderLineSpec line = Assert.Single(OrderLines.March(path[0], order, preview: false));
        Assert.Equal(2, line.Hexes.Length);
    }

    /// <summary>A march with a stored route follows the route, hex by hex.</summary>
    /// <remarks>
    /// <para>Purpose: The line shows the path the unit will take, as in the reference, and not a straight line from the unit to its target.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A unit two hexes into a six-hex route of two turns gets a solid line to the first turn's end and a dashed line on to the target, through every hex of the route after it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStoredRouteIsFollowedHexByHex()
    {
        ImmutableArray<HexCell> route = Path(6);
        StandingOrder order = March([route[0], route[^1]], route[3]) with { Waypoints = [], RouteSegments = [[.. route.Take(4)], [route[3], route[4], route[5]]] };

        ImmutableArray<OrderLineSpec> lines = OrderLines.March(route[1], order, preview: false);

        Assert.Equal(2, lines.Length);
        Assert.Equal(route.Skip(1).Take(3), lines[0].Hexes);
        Assert.Equal(route.Skip(3), lines[1].Hexes);
        Assert.Equal(OrderLineStyle.MovementDashed, lines[1].Style);
    }

    /// <summary>A unit that is not on its stored route draws as before.</summary>
    /// <remarks>
    /// <para>Purpose: A route that does not pass through the unit's hex cannot be cut at the unit, so the line falls back to the unit and its target.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: One line of two hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARouteThatMissesTheUnitIsNotUsed()
    {
        ImmutableArray<HexCell> route = Path(5);
        StandingOrder order = March([route[1], route[^1]], null) with { Waypoints = [], RouteSegments = [[.. route.Skip(1)]] };

        OrderLineSpec line = Assert.Single(OrderLines.March(route[0], order, preview: false));

        Assert.Equal([route[0], route[^1]], line.Hexes);
    }

    /// <summary>Gives a row of distinct hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Neighboring hexes of one cell, so the path is made of real cells.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The given number of different hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">How many hexes.</param>
    private static ImmutableArray<HexCell> Path(int count) => [.. HexGrid.Disk(HexCell.TryParse("831f25fffffffff")!.Value, 2).Take(count)];
}
