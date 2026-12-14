using AgentWars.Core.Consultations;
using AgentWars.Core.Orders;
using AgentWars.Core.Replies;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Operations;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Gives standing orders from the rows of a reply.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's tests of hex codes in <c>assign_order</c> and of the drop reasons of order rows.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplyStandingOrderApplicationTests
{
    private static (LiftArrangement Arranged, ConsultWorkspace Workspace, ReplyContext Context, MatchUnit Land) Open()
    {
        LiftArrangement arranged = LiftArrangement.Build(4, 2, null);
        var workspace = new ConsultWorkspace(arranged.Map, arranged.State, arranged.Seat);
        MatchUnit land = workspace.State.Units.Where(unit => unit.Owner.Seat == arranged.Seat && unit.Type == UnitType.Infantry).OrderBy(unit => unit.Id).First();
        return (arranged, workspace, new ReplyContext(workspace.View.Codes, workspace.View.Units, false, false), land);
    }

    private static ReplyRowEffects Apply(ConsultWorkspace workspace, ReplyContext context, string rows)
    {
        ParsedReply reply = ReplyReader.Read($"{{\"strategy\":\"x\",\"orders\":[{rows}],\"airStrikes\":[],\"ferryOrders\":[],\"callbacks\":[]}}", context)!;
        return ReplyApplication.ApplyRows(workspace, reply, context);
    }

    private static string Assign(MatchUnit unit, string order) => $"{{\"action\":\"assign_order\",\"unitId\":{ReplyFixture.Q(unit.Id.ToString())},\"order\":{order}}}";

    [Fact]
    public void APatrolWithHexCodeWaypointsIsStored()
    {
        (LiftArrangement arranged, ConsultWorkspace workspace, ReplyContext context, MatchUnit land) = Open();
        string first = ReplyFixture.Q(workspace.View.Codes.Code(arranged.InfantryHex));
        string second = ReplyFixture.Q(workspace.View.Codes.Code(arranged.Port));

        ReplyRowEffects effects = Apply(workspace, context, Assign(land, $"{{\"type\":\"patrol\",\"waypoints\":[{first},{second}]}}"));

        Assert.Empty(effects.DropReasons);
        StandingOrder order = workspace.State.StandingOrders[land.Id];
        Assert.Equal(StandingOrderType.Patrol, order.Type);
        Assert.Equal([arranged.InfantryHex, arranged.Port], order.Waypoints);
        Assert.Equal([land.Id.ToString()], effects.StandingOrderUnits);
    }

    [Fact]
    public void APatrolWaypointThatIsNotAPlaceOnTheMapIsRejected()
    {
        (LiftArrangement arranged, ConsultWorkspace workspace, ReplyContext context, MatchUnit land) = Open();
        string first = ReplyFixture.Q(workspace.View.Codes.Code(arranged.InfantryHex));

        ReplyRowEffects effects = Apply(workspace, context, Assign(land, $"{{\"type\":\"patrol\",\"waypoints\":[{first},\"nowhere\"]}}"));

        Assert.Equal($"assign_order {land.Id}: Patrol waypoint 2 is not a place on the operational map (expected a briefing hex code).", Assert.Single(effects.DropReasons));
        Assert.False(workspace.State.StandingOrders.ContainsKey(land.Id));
        Assert.Equal(0, effects.AppliedStandingOrderCount);
    }

    [Fact]
    public void APatrolNeedsTwoWaypoints()
    {
        (_, ConsultWorkspace workspace, ReplyContext context, MatchUnit land) = Open();

        ReplyRowEffects effects = Apply(workspace, context, Assign(land, "{\"type\":\"patrol\",\"waypoints\":[\"nowhere\"]}"));

        Assert.Equal($"assign_order {land.Id}: Patrol requires at least 2 waypoints", Assert.Single(effects.DropReasons));
    }

    [Fact]
    public void ADefendOrderWithAHexCodeStoresTheCell()
    {
        (LiftArrangement arranged, ConsultWorkspace workspace, ReplyContext context, MatchUnit land) = Open();

        ReplyRowEffects effects = Apply(workspace, context, Assign(land, $"{{\"type\":\"defend\",\"defendHex\":{ReplyFixture.Q(workspace.View.Codes.Code(land.Cell))}}}"));

        Assert.Empty(effects.DropReasons);
        Assert.Equal(land.Cell, workspace.State.StandingOrders[land.Id].Target);
        Assert.Equal([land.Id.ToString()], effects.StandingOrderUnits);
        Assert.Equal(arranged.InfantryHex, land.Cell);
    }

    [Fact]
    public void ADefendPostThatNamesNoHexIsRefused()
    {
        (_, ConsultWorkspace workspace, ReplyContext context, MatchUnit land) = Open();

        ReplyRowEffects effects = Apply(workspace, context, Assign(land, "{\"type\":\"defend\",\"defendHex\":\"nowhere\"}"));

        Assert.Equal($"assign_order {land.Id}: Defend requires defendHex coordinates that resolve to an on-map cell.", Assert.Single(effects.DropReasons));
    }

    [Fact]
    public void AnOrderTypeThatIsNotOneOfTheFiveIsRefusedWithTheUnit()
    {
        (_, ConsultWorkspace workspace, ReplyContext context, MatchUnit land) = Open();

        ReplyRowEffects effects = Apply(workspace, context, Assign(land, "{\"type\":\"hold\"}"));

        Assert.Equal($"assign_order {land.Id}: assign_order requires order.type: defend | march | pursue | patrol | hold_fire", Assert.Single(effects.DropReasons));
        Assert.True(effects.EveryActorRowDropped);
    }

    [Fact]
    public void AnUnknownUnitIsNotFoundAndAnOrderThatIsNotAnObjectNeedsAType()
    {
        (_, ConsultWorkspace workspace, ReplyContext context, MatchUnit land) = Open();

        ReplyRowEffects missing = Apply(workspace, context, "{\"action\":\"assign_order\",\"unitId\":\"zz\",\"order\":{\"type\":\"hold_fire\"}}");
        ReplyRowEffects text = Apply(workspace, context, $"{{\"action\":\"assign_order\",\"unitId\":{ReplyFixture.Q(land.Id.ToString())},\"order\":\"hold_fire\"}}");

        Assert.Equal("assign_order zz: Unit not found: zz", Assert.Single(missing.DropReasons));
        Assert.Equal($"assign_order {land.Id}: assign_order requires order.type: defend | march | pursue | patrol | hold_fire", Assert.Single(text.DropReasons));
    }

    [Fact]
    public void AMarchNeedsADestinationAndAPursuitNeedsAVisibleTarget()
    {
        (_, ConsultWorkspace workspace, ReplyContext context, MatchUnit land) = Open();

        ReplyRowEffects march = Apply(workspace, context, Assign(land, "{\"type\":\"march\"}"));
        ReplyRowEffects blank = Apply(workspace, context, Assign(land, "{\"type\":\"pursue\"}"));
        ReplyRowEffects unseen = Apply(workspace, context, Assign(land, "{\"type\":\"pursue\",\"targetUnitId\":\"zz-i1\"}"));

        Assert.Equal($"assign_order {land.Id}: March requires destination coordinates that resolve to an on-map cell.", Assert.Single(march.DropReasons));
        Assert.Equal($"assign_order {land.Id}: Pursue requires targetUnitId", Assert.Single(blank.DropReasons));
        Assert.Equal($"assign_order {land.Id}: Target unit not found: zz-i1", Assert.Single(unseen.DropReasons));
    }

    [Fact]
    public void ACancelOfAnOrderRemovesItAndCountsEvenWhenThereWasNone()
    {
        (_, ConsultWorkspace workspace, ReplyContext context, MatchUnit land) = Open();
        string hold = Assign(land, "{\"type\":\"hold_fire\"}");
        string cancel = $"{{\"action\":\"cancel_order\",\"unitId\":{ReplyFixture.Q(land.Id.ToString())}}}";

        ReplyRowEffects given = Apply(workspace, context, hold);
        Assert.True(workspace.State.StandingOrders.ContainsKey(land.Id));
        ReplyRowEffects cancelled = Apply(workspace, context, cancel);
        ReplyRowEffects again = Apply(workspace, context, cancel);

        Assert.Equal(1, given.AppliedStandingOrderCount);
        Assert.False(workspace.State.StandingOrders.ContainsKey(land.Id));
        Assert.Equal(1, cancelled.AppliedStandingOrderCount);
        Assert.Equal(1, again.AppliedStandingOrderCount);
        Assert.Empty(again.DropReasons);
    }

    [Fact]
    public void AMixedKeptAndDroppedMoveIsNotAllDropped()
    {
        (LiftArrangement arranged, ConsultWorkspace workspace, ReplyContext context, MatchUnit land) = Open();
        string kept = $"{{\"action\":\"explicit_move\",\"unitId\":{ReplyFixture.Q(land.Id.ToString())},\"destination\":{ReplyFixture.Q(workspace.View.Codes.Code(arranged.Port))}}}";
        string dropped = $"{{\"action\":\"explicit_move\",\"unitId\":{ReplyFixture.Q(land.Id.ToString())}}}";

        ReplyRowEffects mixed = Apply(workspace, context, $"{kept},{dropped}");
        ReplyRowEffects none = Apply(workspace, context, dropped);

        Assert.Single(mixed.Moves);
        Assert.False(mixed.EveryActorRowDropped);
        Assert.True(none.EveryActorRowDropped);
        Assert.Contains(none.DropReasons, reason => reason.Contains("explicit_move", StringComparison.Ordinal) && reason.Contains("destination", StringComparison.Ordinal));
    }

    [Fact]
    public void ARepliesWithNoRowsIsNotAllDropped()
    {
        (_, ConsultWorkspace workspace, ReplyContext context, _) = Open();

        ReplyRowEffects effects = Apply(workspace, context, string.Empty);

        Assert.False(effects.EveryActorRowDropped);
    }
}
