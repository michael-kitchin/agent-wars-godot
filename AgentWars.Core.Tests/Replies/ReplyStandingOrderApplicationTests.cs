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
    /// <summary>Builds a seat with four infantry and two ships and picks one infantry unit to command.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests a consult workspace for one seat on a map with a port, a city target and land units.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The arrangement, a workspace for its seat, a reply context with the seat's briefing codes and units (strategic, production group off), and the infantry unit with the lowest id.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the arrangement finds no suitable hexes on the map.</para>
    /// </remarks>
    private static (LiftArrangement Arranged, ConsultWorkspace Workspace, ReplyContext Context, MatchUnit Land) Open()
    {
        LiftArrangement arranged = LiftArrangement.Build(4, 2, null);
        var workspace = new ConsultWorkspace(arranged.Map, arranged.State, arranged.Seat);
        MatchUnit land = workspace.State.Units.Where(unit => unit.Owner.Seat == arranged.Seat && unit.Type == UnitType.Infantry).OrderBy(unit => unit.Id).First();
        return (arranged, workspace, new ReplyContext(workspace.View.Codes, workspace.View.Units, false, false), land);
    }

    /// <summary>Reads order rows inside a reply and applies them to the workspace.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the same envelope around every test's rows so the tests go through the reader and the apply step together.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The effects of the rows: drop reasons, applied standing order count and the other counts the tests read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The workspace the rows change.</param>
    /// <param name="context">The reply context made by Open.</param>
    /// <param name="rows">The JSON text of the order rows, separated by commas, without the brackets.</param>
    /// <returns>What applying the rows did.</returns>
    private static ReplyRowEffects Apply(ConsultWorkspace workspace, ReplyContext context, string rows)
    {
        ParsedReply reply = ReplyReader.Read($"{{\"strategy\":\"x\",\"orders\":[{rows}],\"airStrikes\":[],\"ferryOrders\":[],\"callbacks\":[]}}", context)!;
        return ReplyApplication.ApplyRows(workspace, reply, context);
    }

    /// <summary>Writes an assign_order row for a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short, because every standing order case needs the same wrapper.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The JSON text of one assign_order row that holds the unit id and the order object as given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit that receives the order.</param>
    /// <param name="order">The JSON text of the order object.</param>
    /// <returns>The JSON text of the row.</returns>
    private static string Assign(MatchUnit unit, string order) => $"{{\"action\":\"assign_order\",\"unitId\":{ReplyFixture.Q(unit.Id.ToString())},\"order\":{order}}}";

    /// <summary>A patrol that names two briefing hex codes is stored with the cells of those codes.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that waypoints written as hex codes are resolved to map cells.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No drop reason, a patrol order for the unit with the two cells in order, and the unit listed as given a standing order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A patrol whose second waypoint is not a briefing code is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the reason that tells a model which waypoint was bad.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: One drop reason naming waypoint 2, no stored order and no applied standing order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A patrol with only one waypoint is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the minimum number of waypoints.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: One drop reason that a patrol requires at least 2 waypoints.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APatrolNeedsTwoWaypoints()
    {
        (_, ConsultWorkspace workspace, ReplyContext context, MatchUnit land) = Open();

        ReplyRowEffects effects = Apply(workspace, context, Assign(land, "{\"type\":\"patrol\",\"waypoints\":[\"nowhere\"]}"));

        Assert.Equal($"assign_order {land.Id}: Patrol requires at least 2 waypoints", Assert.Single(effects.DropReasons));
    }

    /// <summary>A defend order with the briefing code of the unit's own hex is stored with that cell as its target.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that defendHex is resolved from a code.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No drop reason, the stored target is the unit's cell, which is the arrangement's infantry hex, and the unit is listed as given an order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A defend order whose defendHex is not a code on the map is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the reason for a defend order with no usable post.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: One drop reason that defend needs defendHex coordinates that resolve to a cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADefendPostThatNamesNoHexIsRefused()
    {
        (_, ConsultWorkspace workspace, ReplyContext context, MatchUnit land) = Open();

        ReplyRowEffects effects = Apply(workspace, context, Assign(land, "{\"type\":\"defend\",\"defendHex\":\"nowhere\"}"));

        Assert.Equal($"assign_order {land.Id}: Defend requires defendHex coordinates that resolve to an on-map cell.", Assert.Single(effects.DropReasons));
    }

    /// <summary>An order of type hold is refused, because only five types exist.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the reason text that lists the five valid types and starts with the unit.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: One drop reason with the list of types, and every actor row of the reply counts as dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOrderTypeThatIsNotOneOfTheFiveIsRefusedWithTheUnit()
    {
        (_, ConsultWorkspace workspace, ReplyContext context, MatchUnit land) = Open();

        ReplyRowEffects effects = Apply(workspace, context, Assign(land, "{\"type\":\"hold\"}"));

        Assert.Equal($"assign_order {land.Id}: assign_order requires order.type: defend | march | pursue | patrol | hold_fire", Assert.Single(effects.DropReasons));
        Assert.True(effects.EveryActorRowDropped);
    }

    /// <summary>A row for an unknown unit and a row whose order is plain text are both refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the two early refusals of assign_order, before any type rule runs.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The unknown unit gives the unit-not-found reason, and the text order gives the reason that an order type is required.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownUnitIsNotFoundAndAnOrderThatIsNotAnObjectNeedsAType()
    {
        (_, ConsultWorkspace workspace, ReplyContext context, MatchUnit land) = Open();

        ReplyRowEffects missing = Apply(workspace, context, "{\"action\":\"assign_order\",\"unitId\":\"zz\",\"order\":{\"type\":\"hold_fire\"}}");
        ReplyRowEffects text = Apply(workspace, context, $"{{\"action\":\"assign_order\",\"unitId\":{ReplyFixture.Q(land.Id.ToString())},\"order\":\"hold_fire\"}}");

        Assert.Equal("assign_order zz: Unit not found: zz", Assert.Single(missing.DropReasons));
        Assert.Equal($"assign_order {land.Id}: assign_order requires order.type: defend | march | pursue | patrol | hold_fire", Assert.Single(text.DropReasons));
    }

    /// <summary>A march with no destination, a pursuit with no target and a pursuit of a unit that is not visible are all refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the target rules of the march and pursue types.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Each case gives one drop reason: march destination, pursue targetUnitId, and target unit not found.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Cancelling a held order removes it, and cancelling again is counted and not an error.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that cancel_order is always counted as applied, as in the reference.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The hold fire order is stored then removed, the give and both cancels each count one applied standing order, and the second cancel has no drop reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A reply with one valid and one incomplete move is not counted as entirely dropped, and one with only the incomplete move is.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the flag the host uses to tell a model that none of its rows worked.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The mixed reply keeps one move and is not all dropped. The reply with only the bad row is all dropped, and its reason names explicit_move and the destination.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A reply with no order rows is not counted as entirely dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that an empty orders list is not read as a failure.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The all-dropped flag is false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARepliesWithNoRowsIsNotAllDropped()
    {
        (_, ConsultWorkspace workspace, ReplyContext context, _) = Open();

        ReplyRowEffects effects = Apply(workspace, context, string.Empty);

        Assert.False(effects.EveryActorRowDropped);
    }
}
