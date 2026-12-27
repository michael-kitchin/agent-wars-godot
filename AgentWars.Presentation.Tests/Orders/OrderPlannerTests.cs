using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Orders;

/// <summary>Tests the planner, the drafts, the Orders tab rows and the range outline.</summary>
/// <remarks>
/// <para>Purpose: A double-click must queue the right orders or say why not, and a draft must replace the right earlier draft.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class OrderPlannerTests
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
    public OrderPlannerTests(MapFixture maps) => _maps = maps;

    /// <summary>Starts a two-seat match and gives its view, state and planner for seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: Every planner test starts from the real opening of Western Europe.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: The map, the view, the planning state and a planner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (GameMap Map, MatchView View, MatchState Planning, OrderPlanner Planner) Open()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        MatchState planning = PlanningState.From(map, view);
        return (map, view, planning, new OrderPlanner(map, planning, view.Seat));
    }

    /// <summary>Finds an own unit of a type, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The tests pick units by type.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: The first own unit of the type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="type">The type.</param>
    private static OwnUnit? UnitOf(MatchView view, UnitType type) => view.Own.Units.FirstOrDefault(unit => unit.Id.Type == type);

    /// <summary>A double-click on a legal hex plans one march for each unit.</summary>
    /// <remarks>
    /// <para>Purpose: The core's assignment rules decide, and a group is all or nothing.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A march plan with one request for the unit, with the target, that clears the selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADoubleClickPlansAMarch()
    {
        (GameMap map, MatchView view, MatchState planning, OrderPlanner planner) = Open();
        OwnUnit unit = Assert.IsType<OwnUnit>(UnitOf(view, UnitType.Infantry));
        OrderPlan? found = null;
        foreach (HexCell target in HexGrid.Disk(unit.Cell, 2).Where(cell => cell != unit.Cell && map.Hexes.ContainsKey(cell)))
        {
            OrderPlan plan = planner.Plan(OrderDrafts.Empty, new PlanRequest { Selection = [unit.Id], Target = target });
            Assert.Equal(StandingOrderAssignment.Assign(map, planning, Owner.Of(view.Seat), new StandingOrderRequest(unit.Id, StandingOrderType.March) { Target = target }).State is not null, plan.Kind == PlanKind.March);
            found ??= plan.Kind == PlanKind.March ? plan : null;
        }

        OrderPlan march = Assert.IsType<OrderPlan>(found);
        Assert.Single(march.Marches);
        Assert.True(march.ClearsSelection);
        Assert.False(march.EndsAim);
    }

    /// <summary>A double-click where every unit already stands deselects, or is ignored on a coin.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's rule for a click on the units' own hex.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Deselect on empty ground, ignore on a coin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADoubleClickWhereTheUnitsStandDeselects()
    {
        (_, MatchView view, _, OrderPlanner planner) = Open();
        OwnUnit unit = view.Own.Units[0];
        var request = new PlanRequest { Selection = [unit.Id], Target = unit.Cell };
        Assert.Equal(PlanKind.Deselect, planner.Plan(OrderDrafts.Empty, request).Kind);
        Assert.Equal(PlanKind.Ignore, planner.Plan(OrderDrafts.Empty, request with { OnPiece = true }).Kind);
        Assert.Equal(PlanKind.Ignore, planner.Plan(OrderDrafts.Empty, request with { Selection = [] }).Kind);
    }

    /// <summary>A mixed selection is refused with the reference's words.</summary>
    /// <remarks>
    /// <para>Purpose: Air and ground units cannot march as a group, and missiles cannot march at all.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The two refusals of the order lifecycle document.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMixedSelectionIsRefused()
    {
        (GameMap map, MatchView view, _, OrderPlanner planner) = Open();
        OwnUnit? air = UnitOf(view, UnitType.Air);
        OwnUnit infantry = Assert.IsType<OwnUnit>(UnitOf(view, UnitType.Infantry));
        HexCell far = map.Hexes.Keys.First(cell => cell != infantry.Cell);
        if (air is not null)
        {
            OrderPlan plan = planner.Plan(OrderDrafts.Empty, new PlanRequest { Selection = [air.Id, infantry.Id], Target = far });
            Assert.Equal(PlanKind.Refused, plan.Kind);
            Assert.Equal(OrderPlanner.MixedAirRefusal, plan.Refusal);
        }

        UnitId missile = new(infantry.Id.Side, UnitType.Missile, 1);
        OrderPlan withMissile = planner.Plan(OrderDrafts.Empty, new PlanRequest { Selection = [missile, infantry.Id], Target = far });
        Assert.Equal(OrderPlanner.MissileMarchRefusal, withMissile.Refusal);
    }

    /// <summary>A refused ranged attack names the unit and keeps nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A group is all or nothing, and the toast says which unit failed.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A refusal that starts with the unit's name, and a plan that neither ends the aim nor changes the drafts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARefusedRangedAttackNamesTheUnit()
    {
        (GameMap map, MatchView view, MatchState planning, OrderPlanner planner) = Open();
        OwnUnit unit = Assert.IsType<OwnUnit>(UnitOf(view, UnitType.Armor) ?? UnitOf(view, UnitType.Naval));
        HexCell empty = map.Hexes.Keys.First(cell => cell != unit.Cell && !planning.Units.Any(other => other.Cell == cell));
        OrderPlan plan = planner.Plan(OrderDrafts.Empty, new PlanRequest { Selection = [unit.Id], Target = empty, Mode = AimMode.Ranged });
        Assert.Equal(PlanKind.Refused, plan.Kind);
        Assert.StartsWith(UnitLabels.Of(unit.Id) + ": ", plan.Refusal, StringComparison.Ordinal);
        Assert.False(plan.EndsAim);
        Assert.False(plan.ClearsSelection);
    }

    /// <summary>An aimed order on a legal target becomes a draft and ends the aim.</summary>
    /// <remarks>
    /// <para>Purpose: A ranged attack at an enemy hex in reach is queued for each selected unit.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: When a legal target exists, a drafts plan that clears the selection and ends the aim. The core's check agrees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAimedOrderOnALegalTargetBecomesADraft()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState truth = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai);
        MatchView view = OpeningMatch.ViewOf(map, truth, 1);
        MatchState planning = PlanningState.From(map, view);
        var planner = new OrderPlanner(map, planning, view.Seat);
        MatchUnit shooter = truth.Units.First(unit => unit.Owner == Owner.Of(view.Seat) && unit.Type == UnitType.Armor);
        MatchUnit target = truth.Units.First(unit => unit.Owner != Owner.Of(view.Seat));
        MatchUnit moved = shooter with { Cell = HexGrid.Disk(target.Cell, 1).First(cell => cell != target.Cell && map.Hexes.ContainsKey(cell)) };
        MatchState close = truth with { Units = [.. truth.Units.Select(unit => unit.Id == shooter.Id ? moved : unit)] };
        MatchView closeView = OpeningMatch.ViewOf(map, close, 1);
        var closePlanner = new OrderPlanner(map, PlanningState.From(map, closeView), closeView.Seat);
        OrderPlan plan = closePlanner.Plan(OrderDrafts.Empty, new PlanRequest { Selection = [shooter.Id], Target = target.Cell, Mode = AimMode.Ranged });
        Assert.Equal(FireRules.Check(map, close, view.Seat, new RangedAttack(shooter.Id, target.Cell)) is null, plan.Kind == PlanKind.Drafts);
        Assert.Equal(PlanKind.Drafts, plan.Kind);
        Assert.Equal(new RangedAttack(shooter.Id, target.Cell), Assert.Single(plan.Drafts!.RangedAttacks));
        Assert.True(plan.ClearsSelection);
        Assert.True(plan.EndsAim);
        Assert.Equal(PlanKind.Refused, planner.Plan(OrderDrafts.Empty, new PlanRequest { Selection = [shooter.Id], Target = target.Cell, Mode = AimMode.Ranged }).Kind);
    }

    /// <summary>A new draft replaces the unit's earlier one, and an air unit keeps one of strike, ferry and drop.</summary>
    /// <remarks>
    /// <para>Purpose: The host refuses a whole Ready when one unit has two air orders, so the newest must win.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each addition replaces and removals leave other units alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DraftsReplaceTheEarlierOrderOfTheUnit()
    {
        var side = new SideCode(SeatKind.Human, 1);
        var air = new UnitId(side, UnitType.Air, 1);
        var other = new UnitId(side, UnitType.Air, 2);
        var armor = new UnitId(side, UnitType.Armor, 1);
        HexCell a = HexCell.Parse("831f9dfffffffff");
        HexCell b = HexCell.Parse("831969fffffffff");
        OrderDrafts drafts = OrderDrafts.Empty.With(new AirStrike(air, a, StrikeTarget.Units)).With(new AirStrike(other, a, StrikeTarget.Urban));
        drafts = drafts.With(new FerryOrder(air, b));
        Assert.Empty(drafts.AirStrikes.Where(order => order.Unit == air));
        Assert.Single(drafts.Ferries);
        drafts = drafts.With(new AirDropOrder(air, a));
        Assert.Empty(drafts.Ferries);
        Assert.Single(drafts.AirDrops);
        drafts = drafts.With(new AirStrike(air, b, StrikeTarget.Airport));
        Assert.Empty(drafts.AirDrops);
        Assert.Equal(2, drafts.AirStrikes.Length);
        drafts = drafts.With(new RangedAttack(armor, a)).With(new RangedAttack(armor, b));
        Assert.Equal(b, Assert.Single(drafts.RangedAttacks).Target);
        Assert.Equal(2, drafts.Without(armor).Count);
        Assert.False(drafts.Without(air).Has(air));
        Assert.True(drafts.Without(air).Has(other));
        Assert.Equal(1, drafts.KeepingUnits(new HashSet<UnitId> { armor }).Count);
        Assert.Empty(drafts.ToOrderSet().Moves);
        Assert.Equal(3, drafts.ToOrderSet().AirStrikes.Length + drafts.ToOrderSet().RangedAttacks.Length);
    }
}
