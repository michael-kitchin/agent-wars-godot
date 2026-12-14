using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Consultations;
using AgentWars.Core.Memories;
using AgentWars.Core.Operations;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Replies;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Applies the choices of a reply: sides to spare, operation commands, and the marks of a consultation.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's tests of the hold-fire choice and of the consultation marks.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplyChoiceApplicationTests
{
    /// <summary>The gates of an ordinary strategic consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The orders and memory groups are on and it is not a battle, so the operation commands and the posture are applied.</para>
    /// <para>When to use: By the tests that apply choices outside a battle.</para>
    /// <para>Expected outcome: A gate value with the orders group on, the memory group on and the battle flag off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ReplyGates Gates = new(true, true, false);

    /// <summary>Opens a workspace on the opening of the exported Europe match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each test a real map and two seats to name in a reply.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A workspace for the first seat, that seat, and the second seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (ConsultWorkspace Workspace, MatchSeat Own, MatchSeat Other) Open()
    {
        (var map, MatchState state) = AiStates.Start(ExportedAi.Match("europe"));
        MatchSeat own = state.Seats[0];
        return (new ConsultWorkspace(map, state, own.Id), own, state.Seats[1]);
    }

    /// <summary>An error in the operation commands drops them and no other part of the reply.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the catch of <c>applyOperationCommands</c>. The offered row has no list of units, which stands in for any fault.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's reason, no operation, and the posture of the same reply.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFaultInTheOperationCommandsKeepsTheRestOfTheReply()
    {
        (ConsultWorkspace workspace, MatchSeat own, _) = Open();
        MatchUnit unit = workspace.State.Units.First(candidate => candidate.Owner.Seat == own.Id);
        OperationCandidate broken = new()
        {
            Method = OperationChoiceMethod.Sea,
            Objective = unit.Cell,
            Muster = unit.Cell,
            Landing = unit.Cell,
            Units = default,
            Carriers = default,
            EtaTurns = 1,
            UrbanCells = 1,
            InEnemyHome = false,
            KnownFortifiedCount = 0,
            Defenders = 0,
            Reinforcers = 0,
            Clear = true,
        };
        ParsedReply reply = new() { Operations = [new OperationCommand.LaunchOption("A")], Posture = Posture.Maritime };

        ReplyChoices choices = ReplyApplication.ApplyChoices(workspace, reply, new ReplyRowEffects(), Gates, [broken]);

        Assert.Contains("operations dropped: the engine could not apply them.", choices.DropReasons);
        CommanderMemory memory = workspace.State.Seats.First(seat => seat.Id == own.Id).Memory;
        Assert.Empty(memory.Operations);
        Assert.Equal(Posture.Maritime, memory.Posture!.Posture);
    }

    /// <summary>Applies a hold-fire choice to a workspace.</summary>
    /// <remarks>
    /// <para>Purpose: Short for the application the reply pipeline runs, so the tests read as the choice and what it left.</para>
    /// <para>When to use: By the tests of the sides to spare.</para>
    /// <para>Expected outcome: The reasons for the codes that were left out or dropped, empty when nothing was refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The workspace that holds the seat's memory.</param>
    /// <param name="choice">The choice the reply gave, or null when it had none.</param>
    private static ImmutableArray<string> Hold(ConsultWorkspace workspace, HoldChoice? choice) => HoldFireApplication.Apply(workspace, choice);

    /// <summary>Reads the sides the seat is sparing in a workspace.</summary>
    /// <remarks>
    /// <para>Purpose: Shows what a hold-fire choice stored in the seat's memory.</para>
    /// <para>When to use: After applying a choice.</para>
    /// <para>Expected outcome: The spared sides of the seat's memory, each with the turn it was first spared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The workspace to read.</param>
    private static ImmutableArray<SparedSide> Spared(ConsultWorkspace workspace) => workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.SparedSides;

    /// <summary>Builds a choice that replaces the list of spared sides with the given codes.</summary>
    /// <remarks>
    /// <para>Purpose: The reader gives such a choice for a list of side codes, and the tests need one without reading a reply.</para>
    /// <para>When to use: To build the input of a hold-fire test.</para>
    /// <para>Expected outcome: A replace choice that holds the codes in the order given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="codes">The side codes to spare.</param>
    private static HoldChoice.Replace Replace(params string[] codes) => new HoldChoice.Replace([.. codes]);

    /// <summary>A missing hold-fire choice leaves the seat's memory as it was.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a reply that never mentions the field cannot change the list of spared sides.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Applying a null choice gives no reasons, and the spared list is still empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReplyWithoutTheFieldWritesNothing()
    {
        (ConsultWorkspace workspace, _, _) = Open();

        Assert.Empty(Hold(workspace, null));
        Assert.Empty(Spared(workspace));
    }

    /// <summary>A replace stores the side it names, by its code or by its ID, and a side already spared keeps its first turn.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the two ways a reply may name a side and that sparing a side again does not move the turn it began.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Naming the other seat by code stores it with the current turn. After the memory holds it from turn 1, naming it by ID leaves the entry at turn 1. Neither gives a reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReplaceStoresTheNamedSideByCodeOrByIdAndKeepsItsFirstTurn()
    {
        (ConsultWorkspace workspace, _, MatchSeat other) = Open();

        Assert.Empty(Hold(workspace, Replace(other.Code.ToString())));
        Assert.Equal([new SparedSide(other.Id, workspace.View.State.TurnNumber)], Spared(workspace));

        workspace.TryApply(state => state.WithSeat(workspace.Seat, seat => seat with { Memory = seat.Memory with { SparedSides = [new SparedSide(other.Id, 1)] } }));
        Assert.Empty(Hold(workspace, Replace(other.Id.ToString())));
        Assert.Equal([new SparedSide(other.Id, 1)], Spared(workspace));
    }

    /// <summary>The seat's own code and an unknown code are left out with a reason, and a list with no usable code changes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a commander cannot spare itself or a side that does not exist, and that a bad list does not clear the stored one.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: A list of the other seat and the own seat stores the other one and gives one reason that names the own code. A list of one over-long unknown code gives a reason with the code cut short and a reason that the choice was dropped, and the stored list still holds the other seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOwnCodeIsLeftOutWithAReasonAndAnUnusableListKeepsTheStoredList()
    {
        (ConsultWorkspace workspace, MatchSeat own, MatchSeat other) = Open();

        string[] reasons = [.. Hold(workspace, Replace(other.Code.ToString(), own.Code.ToString()))];
        Assert.Equal([$"holdAutomaticFireAgainst: \"{own.Code}\" is not an active side other than your own, and was left out."], reasons);

        string[] none = [.. Hold(workspace, Replace("zz-a-code-far-too-long-to-keep"))];
        Assert.Equal(
            [
                "holdAutomaticFireAgainst: \"zz-a-code-fa\" is not an active side other than your own, and was left out.",
                "holdAutomaticFireAgainst dropped: no listed code names an active side other than your own.",
            ],
            none);
        Assert.Equal([other.Id], Spared(workspace).Select(spared => spared.Side));
    }

    /// <summary>A seat that has been knocked out cannot be spared, and a clear choice empties the list.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that only active sides can be named and that the model has a way to take back what it stored.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Naming the knocked-out seat gives one reason that names its code. With that seat in the stored list, a clear choice gives no reasons and leaves the list empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASideThatIsOutCannotBeListedAndAClearEmptiesTheList()
    {
        (ConsultWorkspace workspace, _, MatchSeat other) = Open();
        workspace.TryApply(state => state.WithSeat(other.Id, seat => seat with { Knockout = new SeatKnockout(3, null, []) }));

        string reason = Assert.Single(Hold(workspace, Replace(other.Code.ToString())), reason => reason.Contains($"\"{other.Code}\"", StringComparison.Ordinal));
        Assert.NotNull(reason);

        workspace.TryApply(state => state.WithSeat(workspace.Seat, seat => seat with { Memory = seat.Memory with { SparedSides = [new SparedSide(other.Id, 1)] } }));
        Assert.Empty(Hold(workspace, new HoldChoice.Clear()));
        Assert.Empty(Spared(workspace));
    }

    /// <summary>Marking a consultation three times in one turn leaves one note and one broadcast for that turn.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the marks a finished consultation writes: the last consultation turn, the strategy note and the broadcast.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The memory shows the current turn as the last consultation turn, a single note of that turn with the third strategy, a single broadcast of that turn with the second text (the empty third text does not replace it), and no loss events.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMarksSetTheTurnReplaceTheNoteOfTheSameTurnAndKeepOneBroadcastEachTurn()
    {
        (ConsultWorkspace workspace, _, _) = Open();
        int turn = workspace.View.State.TurnNumber;

        ConsultationMarks.Mark(workspace, "first plan", "We hold the line.");
        ConsultationMarks.Mark(workspace, "second plan", "We advance.");
        ConsultationMarks.Mark(workspace, "third plan", string.Empty);

        CommanderMemory memory = workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory;
        Assert.Equal(turn, memory.LastConsultationTurn);
        Assert.Equal("third plan", Assert.Single(memory.TurnNotes, note => note.TurnNumber == turn).StrategyText);
        Assert.Equal("We advance.", Assert.Single(memory.Broadcasts, row => row.TurnNumber == turn).Body);
        Assert.Empty(memory.LossEvents);
    }

    /// <summary>Cancelling the campaign and an operation that does not exist are refused with a reason each, and the reasons are kept as a note.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the refusals of the operation commands and that the next consultation is shown why they failed.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Applying a reply with a cancel of "campaign" and a cancel of "zz-op9" gives the two reasons in that order, and the seat's operation note holds them joined by spaces.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACancelOfTheCampaignAndOfAnUnknownOperationGiveTheirReasonsAndANoteIsStored()
    {
        (ConsultWorkspace workspace, _, _) = Open();
        ParsedReply reply = new() { Operations = [new OperationCommand.Cancel("campaign"), new OperationCommand.Cancel("zz-op9")] };

        ReplyChoices choices = ReplyApplication.ApplyChoices(workspace, reply, new ReplyRowEffects(), Gates);

        Assert.Equal(
            [
                "operations cancel dropped: the land campaign cannot be cancelled; launch a land option to give it a new target.",
                "operations cancel dropped: zz-op9 is not one of your operations.",
            ],
            choices.DropReasons);
        OperationNote? note = workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.OperationNote;
        Assert.Equal(string.Join(' ', choices.DropReasons), note?.Text);
    }

    /// <summary>In a battle, or with the orders group off, an operation command is not applied.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the gates: only a strategic consultation with orders may run operation commands.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: A cancel of an unknown operation gives no reasons with the battle gate on, and none with the orders gate off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleOrAClosedOrdersGroupAppliesNoOperationCommand()
    {
        (ConsultWorkspace workspace, _, _) = Open();
        ParsedReply reply = new() { Operations = [new OperationCommand.Cancel("zz-op9")] };

        Assert.Empty(ReplyApplication.ApplyChoices(workspace, reply, new ReplyRowEffects(), new ReplyGates(true, true, true)).DropReasons);
        Assert.Empty(ReplyApplication.ApplyChoices(workspace, reply, new ReplyRowEffects(), new ReplyGates(false, true, false)).DropReasons);
    }
}
