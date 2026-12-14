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
    /// <summary>The gates of an ordinary strategic consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The orders and memory groups are on and it is not a battle, so a reply's choices and orders are applied.</para>
    /// <para>When to use: By the tests that build the orders of a reply.</para>
    /// <para>Expected outcome: A gate value with the orders group on, the memory group on and the battle flag off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ReplyGates Gates = new(true, true, false);

    /// <summary>Of rows with the same key, the last is kept and the earlier ones are reported.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the keep-last rule the reference uses for two orders for one unit.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: For a, b, a the discarded rows are one a and the kept rows are b then a. Lists without a repeat discard nothing, and three equal rows discard the first two.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Only the refusal that says a unit can move at most some hexes counts as over budget.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the test that turns a long explicit move into a march, so other refusals do not become marches.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The budget sentence gives true, and the invalid distance and land-only refusals give false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOverBudgetPredicateAcceptsOnlyTheBudgetSentence()
    {
        Assert.True(ExplicitMoveMarch.IsOverBudget("infantry can move at most 1 hex(es)"));
        Assert.False(ExplicitMoveMarch.IsOverBudget("Invalid distance"));
        Assert.False(ExplicitMoveMarch.IsOverBudget("Land units must move to a hex that overlaps a continent or large island."));
    }

    /// <summary>Opens a workspace, a context with production on, and the seat's first infantry on the lift arrangement.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each test a seat with units to order.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: The workspace, the context, the infantry unit with the lowest ID, and the arrangement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (ConsultWorkspace Workspace, ReplyContext Context, MatchUnit Infantry, LiftArrangement Arranged) Open()
    {
        LiftArrangement arranged = LiftArrangement.Build(4, 2, null);
        var workspace = new ConsultWorkspace(arranged.Map, arranged.State, arranged.Seat);
        MatchUnit infantry = workspace.State.Units.Where(unit => unit.Owner.Seat == arranged.Seat && unit.Type == UnitType.Infantry).OrderBy(unit => unit.Id).First();
        return (workspace, new ReplyContext(workspace.View.Codes, workspace.View.Units, false, true), infantry, arranged);
    }

    /// <summary>Reads a reply with the strategy plan, the broadcast hold and the given orders, and builds its outcome.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the whole path from reply text to orders in the order the consultation does: rows, choices, orders.</para>
    /// <para>When to use: Once for each reply under test.</para>
    /// <para>Expected outcome: The outcome: the orders, the reasons that were dropped or held, the moves turned into marches and the picks of the engine.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The workspace the reply is applied to.</param>
    /// <param name="context">The context the reply is read with.</param>
    /// <param name="orders">JSON text of the entries of the orders list, separated by commas.</param>
    private static ReplyOutcome Run(ConsultWorkspace workspace, ReplyContext context, string orders)
    {
        ParsedReply reply = ReplyReader.Read($"{{\"strategy\":\"plan\",\"propaganda\":\"hold\",\"orders\":[{orders}]}}", context)!;
        ReplyRowEffects effects = ReplyApplication.ApplyRows(workspace, reply, context);
        ReplyChoices choices = ReplyApplication.ApplyChoices(workspace, reply, effects, Gates);
        return ReplyOrders.Build(workspace, reply, effects, choices, Gates);
    }

    /// <summary>Writes an explicit move row for a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the orders text of the tests from a unit and a hex.</para>
    /// <para>When to use: In the argument of Run.</para>
    /// <para>Expected outcome: The JSON text of one explicit move row with the unit's ID and the destination's code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The workspace whose codes name the hex.</param>
    /// <param name="unit">The unit to move.</param>
    /// <param name="to">The destination hex.</param>
    private static string Move(ConsultWorkspace workspace, MatchUnit unit, HexCell to) =>
        $"{{\"action\":\"explicit_move\",\"unitId\":\"{unit.Id}\",\"destination\":\"{workspace.View.Codes.Code(to)}\"}}";

    /// <summary>A move to the hex the unit stands on gives no order and a held reason.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the reply does not order a move that has already been made.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The outcome has no moves, and its one held reason says the unit has already arrived at its hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADestinationThatTheUnitStandsOnIsHeldAndNotOrdered()
    {
        (ConsultWorkspace workspace, ReplyContext context, MatchUnit infantry, _) = Open();

        ReplyOutcome outcome = Run(workspace, context, Move(workspace, infantry, infantry.Cell));

        Assert.Empty(outcome.Orders.Moves);
        Assert.Equal($"{UnitLabels.Of(infantry.Id)} -> {infantry.Cell}: already arrived", Assert.Single(outcome.HeldReasons));
    }

    /// <summary>Of two moves for one unit the last is ordered and a reason names the duplicate.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the keep-last rule through the whole reply path.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Two different one-hex destinations the AI check accepts give a single move to the second, and the drop reasons name the duplicate order for the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Tells whether the order check of the AI accepts a move for a unit.</summary>
    /// <remarks>
    /// <para>Purpose: The test needs destinations that would be ordered, so it asks the same check the reply path uses.</para>
    /// <para>When to use: To pick the hexes of the duplicate-move test.</para>
    /// <para>Expected outcome: True when the check gives no refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The workspace that holds the map and state.</param>
    /// <param name="unit">The unit to move.</param>
    /// <param name="to">The destination hex.</param>
    private static bool AiMoveIsFine(ConsultWorkspace workspace, MatchUnit unit, HexCell to) =>
        AiOrderChecks.Move(workspace.Map, workspace.State, workspace.Seat, unit.Id.ToString(), to) is null;

    /// <summary>An explicit move that is too far for one turn becomes a march order, and the unit is ordered to its first step.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the over-budget conversion of the reference.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: On the Europe map, the test tries hexes three to four away until one is converted. That unit then holds a march standing order to the hex, its one move goes to a different hex, and the converted list names it. When no hex converts, the refusals seen are shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A move to the farthest hex of the map is refused with a reason, and the consultation is still marked as done.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a refused order does not stop the strategy and broadcast from being written.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No move is ordered and one reason begins with the unit and the hex. The seat's memory holds the current turn as its last consultation turn, one note with the strategy plan and one broadcast with the text hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Storing the consulted plan keeps the attack picks of the outcome.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the next turn sees the attacks the engine chose for this one.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: After the plan of an empty reply is stored, the seat's planned attacks equal the outcome's attack picks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStoredPlanKeepsThePicksOfTheEngine()
    {
        (ConsultWorkspace workspace, ReplyContext context, _, _) = Open();
        ReplyOutcome outcome = Run(workspace, context, string.Empty);

        ReplyOrders.StoreConsultedPlan(workspace, outcome);

        Assert.Equal(outcome.AttackPicks, workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.PlannedAttacks);
    }
}
