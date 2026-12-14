using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.Memories;
using AgentWars.Core.Operations;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Replies;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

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
    private static readonly ReplyGates Gates = new(true, true, false);

    private static (ConsultWorkspace Workspace, MatchSeat Own, MatchSeat Other) Open()
    {
        (var map, MatchState state) = AiStates.Start(ExportedAi.Match("europe"));
        MatchSeat own = state.Seats[0];
        return (new ConsultWorkspace(map, state, own.Id), own, state.Seats[1]);
    }

    private static ImmutableArray<string> Hold(ConsultWorkspace workspace, HoldChoice? choice) => HoldFireApplication.Apply(workspace, choice);

    private static ImmutableArray<SparedSide> Spared(ConsultWorkspace workspace) => workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.SparedSides;

    private static HoldChoice.Replace Replace(params string[] codes) => new HoldChoice.Replace([.. codes]);

    [Fact]
    public void AReplyWithoutTheFieldWritesNothing()
    {
        (ConsultWorkspace workspace, _, _) = Open();

        Assert.Empty(Hold(workspace, null));
        Assert.Empty(Spared(workspace));
    }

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

    [Fact]
    public void ABattleOrAClosedOrdersGroupAppliesNoOperationCommand()
    {
        (ConsultWorkspace workspace, _, _) = Open();
        ParsedReply reply = new() { Operations = [new OperationCommand.Cancel("zz-op9")] };

        Assert.Empty(ReplyApplication.ApplyChoices(workspace, reply, new ReplyRowEffects(), new ReplyGates(true, true, true)).DropReasons);
        Assert.Empty(ReplyApplication.ApplyChoices(workspace, reply, new ReplyRowEffects(), new ReplyGates(false, true, false)).DropReasons);
    }
}
