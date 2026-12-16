using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Orders;

/// <summary>Tests which order lines flow and which arc.</summary>
/// <remarks>
/// <para>Purpose: March lines and ferry drafts flow, flights, strikes and missiles arc, and ground fire and previews do neither, as the plan of the lines says.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class OrderLineMotionTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow, so the tests share it.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public OrderLineMotionTests(MapFixture maps) => _maps = maps;

    /// <summary>Each draft kind gets the flow and arc that the plan gives it.</summary>
    /// <remarks>
    /// <para>Purpose: A ferry draft flows and arcs, an air strike, an air drop and a missile launch arc, and a ranged attack does neither.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One line for each draft, with the flags of its kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachDraftKindGetsItsFlowAndArc()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        OwnUnit unit = view.Own.Units[0];
        HexCell target = HexGrid.Disk(unit.Cell, 1).First(cell => cell != unit.Cell);
        var drafts = new OrderDrafts
        {
            Ferries = [new FerryOrder(unit.Id, target)],
            RangedAttacks = [new RangedAttack(unit.Id, target)],
            AirStrikes = [new AirStrike(unit.Id, target, StrikeTarget.Units)],
            AirDrops = [new AirDropOrder(unit.Id, target)],
            MissileLaunches = [new MissileLaunch(unit.Id, target)],
        };
        ImmutableArray<OrderLineSpec> lines = OrderLines.Of(view, drafts);
        Assert.Equal(5, lines.Length);
        Assert.Equal((true, true), (lines[0].Flows, lines[0].Arcs));
        Assert.Equal((false, false), (lines[1].Flows, lines[1].Arcs));
        Assert.All(lines.Skip(2), line => Assert.Equal((false, true), (line.Flows, line.Arcs)));
    }

    /// <summary>A march flows, and its hover preview does not.</summary>
    /// <remarks>
    /// <para>Purpose: Only a real march order moves its line. No march arcs.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Both parts of a long march flow when it is not a preview, and neither does when it is one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchFlowsAndItsPreviewDoesNot()
    {
        HexCell start = HexCell.Parse("831f25fffffffff");
        ImmutableArray<HexCell> path = [.. HexGrid.Disk(start, 3).Take(5)];
        var order = new StandingOrder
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
            TurnEnds = [path[2]],
            TurnsRemaining = 1,
            NextMove = null,
        };
        ImmutableArray<OrderLineSpec> real = OrderLines.March(path[0], order, preview: false);
        ImmutableArray<OrderLineSpec> preview = OrderLines.March(path[0], order, preview: true);
        Assert.Equal(2, real.Length);
        Assert.All(real, line => Assert.True(line.Flows && !line.Arcs));
        Assert.All(preview, line => Assert.True(!line.Flows && !line.Arcs));
    }
}
