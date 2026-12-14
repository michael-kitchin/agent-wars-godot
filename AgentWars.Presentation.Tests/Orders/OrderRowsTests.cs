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

/// <summary>Tests the rows of the Orders tab, the range outline and the air drop.</summary>
/// <remarks>
/// <para>Purpose: The tab's words, the outline of a unit's reach and the one order that needs a loaded air unit.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class OrderRowsTests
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
    public OrderRowsTests(MapFixture maps) => _maps = maps;

    /// <summary>The detail line has an arrow, a code, a distance and a note, and leaves out what is unknown.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cases of <c>orderRowDetail.test.ts</c>, with the reference's question mark for a missing part.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The documented text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheDetailLineShowsAQuestionMarkForWhatIsUnknown()
    {
        Assert.Equal("→ E5 · 1h", OrderRows.Detail("E5", 1, null));
        Assert.Equal("→ GK · 2h · Airports", OrderRows.Detail("GK", 2, "Airports"));
        Assert.Equal("→ ? · 3h", OrderRows.Detail(null, 3, null));
        Assert.Equal("→ E5 · ?h", OrderRows.Detail("E5", null, null));
        Assert.Equal("→ ? · ?h", OrderRows.Detail("", null, null));
        Assert.Equal("→ ? · ?h · Ferry", OrderRows.Detail(null, null, "Ferry"));
        Assert.Equal("Production", OrderRows.LabelOf(StrikeTarget.Urban));
        Assert.Equal("Enemy Units", OrderRows.LabelOf(StrikeTarget.Units));
    }

    /// <summary>Every standing march and draft is in exactly one group.</summary>
    /// <remarks>
    /// <para>Purpose: Every queued order that Ready will submit must be listed.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A march, a ferry, a ranged attack, a strike, a drop and a launch each in their group, with codes and distances.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryOrderIsInOneGroup()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState truth = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai);
        MatchUnit infantry = truth.Units.First(unit => unit.Owner == Owner.Of(new SeatId(1)) && unit.Type == UnitType.Infantry);
        HexCell target = HexGrid.Disk(infantry.Cell, 2).First(cell => cell != infantry.Cell && map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain != TerrainKind.Water
            && StandingOrderAssignment.Assign(map, truth, Owner.Of(new SeatId(1)), new StandingOrderRequest(infantry.Id, StandingOrderType.March) { Target = cell }).State is not null);
        truth = StandingOrderAssignment.Assign(map, truth, Owner.Of(new SeatId(1)), new StandingOrderRequest(infantry.Id, StandingOrderType.March) { Target = target }).State!;
        MatchView view = OpeningMatch.ViewOf(map, truth, 1);
        UnitId[] own = [.. view.Own.Units.Select(unit => unit.Id)];
        OrderDrafts drafts = OrderDrafts.Empty
            .With(new FerryOrder(own[1], target))
            .With(new RangedAttack(own[2], target))
            .With(new AirStrike(own[3], target, StrikeTarget.Airport))
            .With(new AirDropOrder(own[4], target))
            .With(new MissileLaunch(own[5], target));
        ImmutableArray<ImmutableArray<OrderRow>> groups = OrderRows.Of(map, view, drafts);
        Assert.Equal(6, OrderRows.CountOf(groups));
        Assert.Equal([2, 1, 2, 1], groups.Select(rows => rows.Length));
        Assert.False(groups[(int)OrderGroup.Movement][0].IsDraft);
        Assert.EndsWith(" · Ferry", groups[(int)OrderGroup.Movement][1].Detail, StringComparison.Ordinal);
        Assert.EndsWith(" · Airports", groups[(int)OrderGroup.AirStrikes][0].Detail, StringComparison.Ordinal);
        Assert.EndsWith(" · Air drop", groups[(int)OrderGroup.AirStrikes][1].Detail, StringComparison.Ordinal);
        Assert.All(groups.SelectMany(rows => rows), row => Assert.StartsWith("→ ", row.Detail, StringComparison.Ordinal));
        Assert.Equal("Movement", OrderRows.HeadingOf(OrderGroup.Movement));
        Assert.Equal("Missile launches", OrderRows.HeadingOf(OrderGroup.MissileLaunches));
    }

    /// <summary>One armored unit reaches a disk of seven hexes, and its outline is one loop.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the reach and the outline on a shape whose answer is known: the 18 outer edges of a hex and its six neighbors.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Seven hexes, one loop of 19 points (18 edges), and two loops for a ring with a hole.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReachHasAnOutline()
    {
        GameMap map = _maps.Map("western_europe");
        HexCell middle = map.Hexes.Keys.First(cell => HexGrid.Disk(cell, 3).All(map.Hexes.ContainsKey) && !HexGrid.Disk(cell, 3).Any(near => HexGrid.Boundary(near).Length != 6));
        ImmutableSortedSet<HexCell> reach = RangePerimeter.RangedReach(map, [(UnitType.Armor, middle), (UnitType.Infantry, middle)]);
        Assert.Equal(7, reach.Count);
        ImmutableArray<ImmutableArray<AgentWars.Core.Geometry.LatLng>> loops = RangePerimeter.Loops(reach);
        Assert.Equal(19, Assert.Single(loops).Length);
        Assert.Empty(RangePerimeter.RangedReach(map, [(UnitType.Infantry, middle), (UnitType.Air, middle)]));
        Assert.Equal(HexGrid.Disk(middle, 3).Length, RangePerimeter.StrikeReach(map, [(UnitType.Air, middle)]).Count);
        Assert.Equal(2, RangePerimeter.Loops(HexGrid.Disk(middle, 2).Where(cell => cell != middle).ToHashSet()).Length);
        Assert.Empty(RangePerimeter.Loops(new HashSet<HexCell>()));
        Assert.Empty(RangePerimeter.LaunchReach(map, [(UnitType.Armor, middle)]));
        Assert.NotEmpty(RangePerimeter.LaunchReach(map, [(UnitType.Missile, middle)]));
    }

    /// <summary>An air unit with infantry aboard can drop it on a hex in reach.</summary>
    /// <remarks>
    /// <para>Purpose: No match opens with infantry aboard, so the drop is built by hand and compared with the core's rule.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The planner queues a drop exactly when the core accepts it on the true state, and the drop replaces the unit's strike.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirDropIsPlannedLikeTheCoreChecksIt()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState opening = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai);
        Owner owner = Owner.Of(new SeatId(1));
        MatchUnit air = opening.Units.First(unit => unit.Owner == owner && unit.Type == UnitType.Air);
        MatchUnit infantry = opening.Units.First(unit => unit.Owner == owner && unit.Type == UnitType.Infantry);
        MatchState truth = opening with { Units = [.. opening.Units.Select(unit => unit.Id == infantry.Id ? unit with { Cell = air.Cell, Carrier = air.Id } : unit)] };
        MatchView view = OpeningMatch.ViewOf(map, truth, 1);
        var planner = new OrderPlanner(map, PlanningState.From(map, view), view.Seat);
        int accepted = 0;
        foreach (HexCell cell in HexGrid.Disk(air.Cell, 3).Where(map.Hexes.ContainsKey))
        {
            OrderPlan plan = planner.Plan(OrderDrafts.Empty.With(new AirStrike(air.Id, cell, StrikeTarget.Units)), new PlanRequest { Selection = [air.Id], Target = cell, Mode = AimMode.Drop });
            Assert.Equal(AirRules.Check(map, truth, view.Seat, new AirDropOrder(air.Id, cell)) is null, plan.Kind == PlanKind.Drafts);
            if (plan.Kind == PlanKind.Drafts)
            {
                accepted++;
                Assert.Empty(plan.Drafts!.AirStrikes);
                Assert.Single(plan.Drafts.AirDrops);
            }
        }

        Assert.True(accepted > 0, "No hex in reach accepted an air drop.");
    }
}
