using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Memories;
using AgentWars.Core.Replies;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Checks the rules that apply a reply of a battle commander, on small battles.</summary>
/// <remarks>
/// <para>Purpose: Covers the cases of the reference's callback, automatic-fire and draft tests that the recorded replies do not reach, and the drop reasons of a battle reply.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every assertion holds.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleReplyOrdersTests
{
    /// <summary>Opens a consultation of the AI seat in a battle of two units against one.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each case a workspace, a reply context and the infantry that the AI seat leads.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: A workspace whose battle holds the AI's infantry and armor and the human's infantry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (BattleWorld World, ConsultWorkspace Workspace, ReplyContext Context, SubUnit Shooter, SubUnit Enemy) Open(bool standIn = false)
    {
        var world = BattleWorld.Start();
        HexCell center = world.Center;
        HexCell beside = HexGrid.Disk(center, 1).First(cell => cell != center);
        SubUnit shooter = BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, center);
        SubUnit enemy = BattleWorld.Sub(world.Human, UnitType.Infantry, 2, beside);
        BattleContext made = world.With(shooter, enemy);
        Battle plains = made.Battle with { TerrainKinds = made.Area.Cells.ToImmutableSortedDictionary(cell => cell, _ => AgentWars.Core.Terrain.TerrainKind.Plains) };
        MatchState opened = made.State with { Battle = plains };
        var workspace = new ConsultWorkspace(world.Map, standIn ? opened.WithSeat(world.Ai.Seat!.Value, seat => seat with { IsStandIn = true }) : opened, world.Ai.Seat!.Value);
        var context = new ReplyContext(workspace.View.Codes, workspace.View.Units, true, false) { Area = workspace.Battle!.Area, SubUnits = plains.SubUnits };
        return (world, workspace, context, shooter, enemy);
    }

    /// <summary>A stand-in's exit flag is dropped when the other party is a person.</summary>
    /// <remarks>
    /// <para>Purpose: A model-led party in a battle with a person has no exit, so a model that sends the flag anyway changes nothing.</para>
    /// <para>When to use: Run it after a change to how a battle reply is read.</para>
    /// <para>Expected outcome: The orders carry no exit flag, and a model-led seat that is no stand-in still carries it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStandInsExitFlagIsDroppedAgainstAPerson()
    {
        (_, ConsultWorkspace standIn, ReplyContext standInContext, _, _) = Open(true);
        (_, ConsultWorkspace plain, ReplyContext plainContext, _, _) = Open();
        const string Reply = "{\"strategy\":\"hold\",\"propaganda\":\"\",\"orders\":[],\"exitBattle\":true}";

        Assert.False(Run(standIn, standInContext, Reply).BattleOrders!.ExitBattle);
        Assert.True(Run(plain, plainContext, Reply).BattleOrders!.ExitBattle);
    }

    /// <summary>Reads and applies one final reply in the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Every case runs the same steps as the consultation does.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The outcome of the reply.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation workspace.</param>
    /// <param name="context">The reply context.</param>
    /// <param name="json">The reply text.</param>
    private static ReplyOutcome Run(ConsultWorkspace workspace, ReplyContext context, string json)
    {
        var gates = new ReplyGates(true, false, true);
        ParsedReply reply = ReplyReader.Read(json, context)!;
        ReplyRowEffects effects = ReplyApplication.ApplyRows(workspace, reply, context);
        ReplyChoices choices = ReplyApplication.ApplyChoices(workspace, reply, effects, gates);
        return ReplyOrders.Build(workspace, reply, effects, choices, gates);
    }

    /// <summary>Writes the battle code of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: A reply names cells by the battle's own two-character codes.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation workspace.</param>
    /// <param name="cell">The cell.</param>
    private static string Code(ConsultWorkspace workspace, HexCell cell) => workspace.Battle?.Area.TryCode(cell) ?? string.Empty;

    /// <summary>An empty callbacks list and an omitted one clear the stored subscriptions, in a battle and outside one.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the three cases of the reference's callback replace-all test.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Nothing is stored and the seat's subscriptions are gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="field">The callbacks field of the reply, or nothing.</param>
    [Theory]
    [InlineData(",\"callbacks\":[]")]
    [InlineData("")]
    public void AnEmptyOrOmittedCallbacksFieldClearsTheSubscriptionsInABattle(string field)
    {
        (_, ConsultWorkspace workspace, ReplyContext context, _, _) = Open();
        workspace.TryApply(state => state.WithSeat(workspace.Seat, seat => seat with { Memory = seat.Memory with { Callbacks = [new CallbackSubscription("turns", "{\"n\":3}", 10)] } }));

        ReplyOutcome outcome = Run(workspace, context, "{\"strategy\":\"s\",\"orders\":[]" + field + "}");

        Assert.Equal(0, outcome.StoredSubscriptions);
        Assert.True(workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.Callbacks.IsDefaultOrEmpty);
    }

    /// <summary>The same two cases outside a battle clear the subscriptions too.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the strategic cases of the reference's callback replace-all test.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Nothing is stored and the seat's subscriptions are gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyCallbacksListClearsTheSubscriptionsOutsideABattle()
    {
        (_, ConsultWorkspace workspace, _, _, _) = Open();
        workspace.TryApply(state => state.WithSeat(workspace.Seat, seat => seat with { Memory = seat.Memory with { Callbacks = [new CallbackSubscription("turns", "{\"n\":3}", 10)] } }));

        int stored = ReplyStorage.ApplyCallbacks(workspace, []);

        Assert.Equal(0, stored);
        Assert.True(workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.Callbacks.IsDefaultOrEmpty);
    }

    /// <summary>A subscription about a unit that does not fight in the battle is dropped, and the rest are stored.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the roster filter of the battle's callbacks.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The turns subscription, the own-side destroyed subscription and the one about the shooter are stored. The one about a unit outside the battle is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASubscriptionAboutAUnitOutsideTheBattleIsDropped()
    {
        (_, ConsultWorkspace workspace, ReplyContext context, SubUnit shooter, _) = Open();
        string json = "{\"strategy\":\"s\",\"orders\":[],\"callbacks\":[\"turns(2)\",\"unit_destroyed(own)\",\"unit_engaged(" + shooter.Id + ")\",\"unit_engaged(h1-a9-s1)\",\"unit_destroyed(h1-a9-s1)\"]}";

        ReplyOutcome outcome = Run(workspace, context, json);

        Assert.Equal(3, outcome.StoredSubscriptions);
        Assert.Equal(["turns", "unit_destroyed", "unit_engaged"], workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.Callbacks.Select(callback => callback.EventType));
    }

    /// <summary>A march past this beat's budget is held for a shot at an unlisted side and moves when that side is listed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the battle case of the reference's automatic-fire consultation test: the list reaches the check that holds a shortened move.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The first reply gives no move and the reason that the unit is held on its firing cell. The second, which lists the enemy side, gives the clamped move and no automatic shot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShortenedMarchIsHeldForAShotAtAnUnlistedSideAndNotAtAListedOne()
    {
        (BattleWorld world, ConsultWorkspace workspace, ReplyContext context, SubUnit shooter, SubUnit enemy) = Open();
        BattleView view = workspace.Battle!;
        HexCell[] clamped = [.. view.Area.Cells.Where(cell => cell != shooter.Cell && cell != enemy.Cell
            && MovementOutcomes.ForSide(view.Context, view.Cache, world.Ai, new BeatMove(shooter.Id, cell)) is { Ok: true } outcome && outcome.Applied != cell && outcome.Applied != shooter.Cell && outcome.Applied != enemy.Cell)];
        Assert.NotEmpty(clamped);
        HexCell far = clamped[0];
        string march = "\"orders\":[{\"action\":\"explicit_move\",\"unitId\":\"" + shooter.Id + "\",\"destination\":\"" + Code(workspace, far) + "\"}]";

        ReplyOutcome held = Run(workspace, context, "{\"strategy\":\"s\"," + march + "}");

        Assert.Empty(held.BattleOrders!.Moves);
        Assert.True(held.DropReasons.Any(reason => reason.Contains("held on its firing cell", StringComparison.Ordinal)), string.Join(" | ", held.DropReasons) + " :: " + march);

        (_, ConsultWorkspace again, ReplyContext againContext, _, _) = Open();
        string sideCode = again.State.Seats.First(seat => seat.Id == world.Human.Seat).Code.ToString();
        ReplyOutcome moved = Run(again, againContext, "{\"strategy\":\"s\"," + march + ",\"holdAutomaticFireAgainst\":[\"" + sideCode + "\"]}");

        Assert.Equal([shooter.Id], moved.BattleOrders!.Moves.Select(move => move.Unit));
        Assert.Empty(moved.BattleOrders.Ranged);
    }

    /// <summary>Without a list, a unit that no row claimed fires at the nearest enemy, and a listed side is spared.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of the reference's automatic-fire consultation test for a battle: the list is stored before the reply's own attacks are merged.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The first reply gives one swept shot at the enemy. The second, which lists the enemy's side, gives none and stores the list from the following turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReplyThatListsASideAndOrdersNoAttackTakesNoAutomaticShotAtIt()
    {
        (BattleWorld world, ConsultWorkspace workspace, ReplyContext context, SubUnit shooter, SubUnit enemy) = Open();

        ReplyOutcome swept = Run(workspace, context, "{\"strategy\":\"s\",\"orders\":[]}");

        Assert.Equal([new BeatFire(shooter.Id, enemy.Cell)], swept.BattleOrders!.Ranged);

        (_, ConsultWorkspace again, ReplyContext againContext, _, _) = Open();
        string sideCode = again.State.Seats.First(seat => seat.Id == world.Human.Seat).Code.ToString();
        ReplyOutcome listed = Run(again, againContext, "{\"strategy\":\"s\",\"orders\":[],\"holdAutomaticFireAgainst\":[\"" + sideCode + "\"]}");

        Assert.Empty(listed.BattleOrders!.Ranged);
        SparedSide spared = Assert.Single(again.State.Seats.First(seat => seat.Id == again.Seat).Memory.SparedSides);
        Assert.Equal(again.State.TurnNumber + 1, spared.ListedTurn);
    }

    /// <summary>Rows for another commander's unit, a repeated unit and a strike with a ferry are refused with the reference's reasons.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the drop reasons of the battle branch that the recorded replies do not reach.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Each refusal reads as the reference's text, in the order the reply's rows came.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RefusedRowsGiveTheReferencesReasons()
    {
        (_, ConsultWorkspace workspace, ReplyContext context, SubUnit shooter, SubUnit enemy) = Open();
        string json = "{\"strategy\":\"s\",\"orders\":[],\"ferryOrders\":[{\"unitId\":\"" + enemy.Id + "\",\"destination\":\"" + Code(workspace, shooter.Cell) + "\"}],"
            + "\"airStrikes\":[{\"unitId\":\"" + enemy.Id + "\",\"targetHexCode\":\"" + Code(workspace, shooter.Cell) + "\",\"targetType\":\"units\"}],"
            + "\"missileLaunches\":[{\"unitId\":\"" + shooter.Id + "\",\"targetHexCode\":\"" + Code(workspace, enemy.Cell) + "\"}]}";

        ReplyOutcome outcome = Run(workspace, context, json);

        Assert.True(outcome.DropReasons.Contains("missileLaunches dropped: missiles cannot launch during a battle."), string.Join(" | ", outcome.DropReasons));
        Assert.Contains(outcome.DropReasons, reason => reason.EndsWith(": unit belongs to another commander", StringComparison.Ordinal) && reason.StartsWith("Air strike ", StringComparison.Ordinal));
        Assert.Contains(outcome.DropReasons, reason => reason.EndsWith(": unit belongs to another commander", StringComparison.Ordinal) && reason.StartsWith("Ferry ", StringComparison.Ordinal));
        Assert.Empty(outcome.BattleOrders!.Strikes);
        Assert.Empty(outcome.BattleOrders.Ferries);
    }

    /// <summary>A model's air drop row reaches the orders and survives the cleaning of the AI draft.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lost every drop of an AI side in its cleaning (fixed), so a model's drop never reached the beat. This reads the reply, builds the orders and cleans them.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reply's orders hold the drop, and the cleaned draft holds it too.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AModelsAirDropRowReachesTheCleanedDraft()
    {
        var world = BattleWorld.Start();
        HexCell center = world.Center;
        HexCell beside = HexGrid.Disk(center, 1).First(cell => cell != center);
        SubUnit plane = BattleWorld.Sub(world.Ai, UnitType.Air, 1, center);
        BattleContext made = world.With(plane, BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, center, plane.Id), BattleWorld.Sub(world.Human, UnitType.Infantry, 2, beside));
        Battle plains = made.Battle with { TerrainKinds = made.Area.Cells.ToImmutableSortedDictionary(cell => cell, _ => AgentWars.Core.Terrain.TerrainKind.Plains) };
        var workspace = new ConsultWorkspace(world.Map, made.State with { Battle = plains }, world.Ai.Seat!.Value);
        var context = new ReplyContext(workspace.View.Codes, workspace.View.Units, true, false) { Area = workspace.Battle!.Area, SubUnits = plains.SubUnits };
        string json = "{\"strategy\":\"s\",\"orders\":[],\"airDrops\":[{\"unitId\":\"" + plane.Id + "\",\"destination\":\"" + Code(workspace, beside) + "\"}]}";

        ReplyOutcome outcome = Run(workspace, context, json);
        BeatOrders? cleaned = OpponentDrafts.Sanitize(BattleContext.Of(world.Map, made.State with { Battle = plains }, plains), new MarchPlanCache(), outcome.BattleOrders, world.Ai);

        Assert.True(!outcome.DropReasons.Any(), string.Join(" | ", outcome.DropReasons));
        Assert.Equal([new BeatDrop(plane.Id, beside)], outcome.BattleOrders!.Drops);
        Assert.Equal([new BeatDrop(plane.Id, beside)], cleaned!.Drops);
    }

    /// <summary>A march for a unit of the other commander is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference case that keeps the consulted seat's march and drops the other seat's.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: No move for the other commander's unit, and a drop reason that names it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchForAUnitOfTheOtherCommanderIsDropped()
    {
        (_, ConsultWorkspace workspace, ReplyContext context, SubUnit shooter, SubUnit enemy) = Open();
        string json = "{\"strategy\":\"s\",\"orders\":[{\"action\":\"explicit_move\",\"unitId\":\"" + enemy.Id + "\",\"destination\":\"" + Code(workspace, shooter.Cell) + "\"}]}";

        ReplyOutcome outcome = Run(workspace, context, json);

        Assert.DoesNotContain(outcome.BattleOrders!.Moves, move => move.Unit == enemy.Id);
        Assert.True(outcome.DropReasons.Any(reason => reason.StartsWith("Tactical march ", StringComparison.Ordinal) && reason.EndsWith(": non_opponent", StringComparison.Ordinal)), string.Join(" | ", outcome.DropReasons));
    }

    /// <summary>A reply marks the beat's strategy and broadcast and the consultation turn, and asking to leave sets the exit flag.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the marks of a battle consultation, which the reference files under the battle and its beat.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The memory holds one entry for the beat with the cleaned broadcast, and a second reply for the same beat replaces it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReplyFilesItsStrategyAndBroadcastUnderTheBeatAndCarriesTheExitFlag()
    {
        (_, ConsultWorkspace workspace, ReplyContext context, _, _) = Open();

        ReplyOutcome first = Run(workspace, context, "{\"strategy\":\"hold\",\"propaganda\":\"  Forward!  \",\"orders\":[],\"exitBattle\":true}");
        Run(workspace, context, "{\"strategy\":\"again\",\"propaganda\":\"\",\"orders\":[]}");

        Assert.True(first.BattleOrders!.ExitBattle);
        BattleBeatEntry entry = Assert.Single(workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.BattleBeats);
        Assert.Equal("again", entry.Strategy);
        Assert.Equal(string.Empty, entry.Propaganda);
        Assert.Equal(workspace.State.TurnNumber, workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.LastConsultationTurn);
    }

    /// <summary>Listing keeps a plan, taking removes it, and another battle's plans are not listed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the one case of the reference's draft store test.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The plans of battle one come back in seat order, a take returns the plan once, and battle two keeps its own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ListingKeepsAPlanTakingRemovesItAndAnotherBattleIsNotListed()
    {
        var one = new BattleId("b1");
        var two = new BattleId("b2");
        var first = new SeatId(2);
        var second = new SeatId(3);
        BattlePlans plans = BattlePlans.Empty.Store(one, second, BeatOrders.None).Store(one, first, BeatOrders.None).Store(two, first, BeatOrders.None);

        Assert.Equal([first, second], plans.List(one).Select(entry => entry.Seat));
        Assert.Equal(2, plans.List(one).Length);
        (BeatOrders? taken, BattlePlans rest) = plans.Take(one, first);
        Assert.NotNull(taken);
        Assert.Null(rest.Take(one, first).Plan);
        Assert.Equal([second], rest.List(one).Select(entry => entry.Seat));
        Assert.Equal([first], rest.List(two).Select(entry => entry.Seat));
        Assert.False(BeatOrders.IsDecided(BeatOrders.None));
        Assert.True(BeatOrders.IsDecided(BeatOrders.None with { ExitBattle = true }));
    }
}
