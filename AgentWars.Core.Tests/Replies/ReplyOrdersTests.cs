using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Replies;
using AgentWars.Core.State;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Operations;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Builds the orders of a final reply: the last of two rows counts, long moves march, and the marks are written.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's tests of the keep-last rule and of the over-budget move, and covers the steps that join them.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplyOrdersTests
{
    private static readonly ReplyGates Gates = new(true, true, false);

    [Fact]
    public void KeepLastReportsEarlierRowsAndKeepsTheLastOne()
    {
        string[] rows = ["a", "b", "a"];
        Assert.Equal(["a"], ReplyDuplicates.Discarded(rows, row => row));
        Assert.Equal(["b", "a"], ReplyDuplicates.KeepLast(rows, row => row));
        Assert.Empty(ReplyDuplicates.Discarded(["a", "b"], row => row));
        Assert.Equal(["a", "a"], ReplyDuplicates.Discarded(["a", "a", "a"], row => row));
        Assert.Equal(["a", "b"], ReplyDuplicates.Discarded(["a", "b", "a", "b"], row => row));
    }

    [Fact]
    public void TheOverBudgetPredicateAcceptsOnlyTheBudgetSentence()
    {
        Assert.True(ExplicitMoveMarch.IsOverBudget("infantry can move at most 1 hex(es)"));
        Assert.False(ExplicitMoveMarch.IsOverBudget("Invalid distance"));
        Assert.False(ExplicitMoveMarch.IsOverBudget("Land units must move to a hex that overlaps a continent or large island."));
    }

    private static (ConsultWorkspace Workspace, ReplyContext Context, MatchUnit Infantry, LiftArrangement Arranged) Open()
    {
        LiftArrangement arranged = LiftArrangement.Build(4, 2, null);
        var workspace = new ConsultWorkspace(arranged.Map, arranged.State, arranged.Seat);
        MatchUnit infantry = workspace.State.Units.Where(unit => unit.Owner.Seat == arranged.Seat && unit.Type == UnitType.Infantry).OrderBy(unit => unit.Id).First();
        return (workspace, new ReplyContext(workspace.View.Codes, workspace.View.Units, false, true), infantry, arranged);
    }

    private static ReplyOutcome Run(ConsultWorkspace workspace, ReplyContext context, string orders)
    {
        ParsedReply reply = ReplyReader.Read($"{{\"strategy\":\"plan\",\"propaganda\":\"hold\",\"orders\":[{orders}]}}", context)!;
        ReplyRowEffects effects = ReplyApplication.ApplyRows(workspace, reply, context);
        ReplyChoices choices = ReplyApplication.ApplyChoices(workspace, reply, effects, Gates);
        return ReplyOrders.Build(workspace, reply, effects, choices, Gates);
    }

    private static string Move(ConsultWorkspace workspace, MatchUnit unit, HexCell to) =>
        $"{{\"action\":\"explicit_move\",\"unitId\":\"{unit.Id}\",\"destination\":\"{workspace.View.Codes.Code(to)}\"}}";

    [Fact]
    public void ADestinationThatTheUnitStandsOnIsHeldAndNotOrdered()
    {
        (ConsultWorkspace workspace, ReplyContext context, MatchUnit infantry, _) = Open();

        ReplyOutcome outcome = Run(workspace, context, Move(workspace, infantry, infantry.Cell));

        Assert.Empty(outcome.Orders.Moves);
        Assert.Equal($"{UnitLabels.Of(infantry.Id)} -> {infantry.Cell}: already arrived", Assert.Single(outcome.HeldReasons));
    }

    [Fact]
    public void TwoMovesForOneUnitPlayTheLastAndNameTheEarlierOne()
    {
        (ConsultWorkspace workspace, ReplyContext context, MatchUnit infantry, _) = Open();
        HexCell first = HexGrid.Disk(infantry.Cell, 1).First(cell => cell != infantry.Cell && AiMoveIsFine(workspace, infantry, cell));
        HexCell second = HexGrid.Disk(infantry.Cell, 1).First(cell => cell != infantry.Cell && cell != first && AiMoveIsFine(workspace, infantry, cell));

        ReplyOutcome outcome = Run(workspace, context, $"{Move(workspace, infantry, first)},{Move(workspace, infantry, second)}");

        Assert.Equal(new UnitMove(infantry.Id, second), Assert.Single(outcome.Orders.Moves));
        Assert.Contains($"Duplicate order for {UnitLabels.Of(infantry.Id)}", outcome.DropReasons);
    }

    private static bool AiMoveIsFine(ConsultWorkspace workspace, MatchUnit unit, HexCell to) =>
        AiOrderChecks.Move(workspace.Map, workspace.State, workspace.Seat, unit.Id.ToString(), to) is null;

    [Fact]
    public void AMoveLongerThanOneTurnBecomesAMarchWithItsFirstStep()
    {
        (var map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        SeatId seat = start.Seats[0].Id;
        var workspace = new ConsultWorkspace(map, start, seat);
        var context = new ReplyContext(workspace.View.Codes, workspace.View.Units, false, true);
        MatchUnit infantry = workspace.State.Units.Where(unit => unit.Owner.Seat == seat && unit.Type == UnitType.Infantry && unit.Carrier is null).OrderBy(unit => unit.Id).First();
        ReplyOutcome? converted = null;
        HashSet<string> seen = [];
        foreach (HexCell cell in HexGrid.Disk(infantry.Cell, 4).Where(cell => HexRange.Distance(infantry.Cell, cell) >= 3))
        {
            var trial = new ConsultWorkspace(workspace.Map, workspace.State, workspace.Seat);
            ReplyOutcome outcome = Run(trial, context, Move(trial, infantry, cell));
            if (outcome.ConvertedToMarch.Length == 0)
            {
                seen.Add(string.Join('|', outcome.DropReasons));
                continue;
            }

            converted = outcome;
            StandingOrder order = trial.State.StandingOrders[infantry.Id];
            Assert.Equal(StandingOrderType.March, order.Type);
            Assert.Equal(cell, order.Target);
            Assert.NotEqual(cell, Assert.Single(outcome.Orders.Moves).To);
            break;
        }

        Assert.True(converted is not null, string.Join("\n", seen));
        Assert.Equal([infantry.Id], converted.ConvertedToMarch);
    }

    [Fact]
    public void AnUnreachableDestinationGivesItsReasonAndMarksTheConsultation()
    {
        (ConsultWorkspace workspace, ReplyContext context, MatchUnit infantry, LiftArrangement arranged) = Open();
        HexCell far = workspace.Map.Hexes.Keys.OrderByDescending(cell => HexRange.Distance(infantry.Cell, cell) ?? 0).First();

        ReplyOutcome outcome = Run(workspace, context, Move(workspace, infantry, far));

        Assert.Empty(outcome.Orders.Moves);
        Assert.StartsWith($"{UnitLabels.Of(infantry.Id)} -> {far}: ", Assert.Single(outcome.DropReasons), StringComparison.Ordinal);
        AgentWars.Core.Memories.CommanderMemory memory = workspace.State.Seats.First(seat => seat.Id == arranged.Seat).Memory;
        Assert.Equal(workspace.View.State.TurnNumber, memory.LastConsultationTurn);
        Assert.Equal("plan", Assert.Single(memory.TurnNotes).StrategyText);
        Assert.Equal("hold", Assert.Single(memory.Broadcasts).Body);
    }

    [Fact]
    public void AStoredPlanKeepsThePicksOfTheEngine()
    {
        (ConsultWorkspace workspace, ReplyContext context, _, _) = Open();
        ReplyOutcome outcome = Run(workspace, context, string.Empty);

        ReplyOrders.StoreConsultedPlan(workspace, outcome);

        Assert.Equal(outcome.AttackPicks, workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.PlannedAttacks);
    }
}
