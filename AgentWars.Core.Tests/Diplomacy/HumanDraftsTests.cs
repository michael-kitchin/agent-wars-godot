using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Tests the rules for a human's unsent messages.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>humanSideMessages.test.ts</c>, apart from the case about dropped database tables.</para>
/// <para>When to use: In every run of the core tests.</para>
/// <para>Expected outcome: The refusals, the replacing of drafts and the sending as the reference does them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HumanDraftsTests
{
    /// <summary>The human seat of the test matches.</summary>
    /// <remarks>
    /// <para>Purpose: Names the writer once.</para>
    /// <para>When to use: By every test that has a human.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Human = new(1);

    /// <summary>The first AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: The recipient that stays in the match.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId First = new(2);

    /// <summary>The second AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: The recipient that falls out of the match.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Second = new(3);

    /// <summary>Staging replaces a draft, refuses a bad recipient, and sending delivers the rest.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case: the cleaned text, one draft for each recipient, the refusals, a draft to a side that fell, and the delivery of what is left, once.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The exact texts, one message delivered, and nothing delivered the second time.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void StagingReplacesADraftRefusesABadRecipientAndSendingDeliversTheRest()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        state = HumanDrafts.Stage(state, true, Human, First, "  first   draft ").State;
        DraftResult second = HumanDrafts.Stage(state, true, Human, First, "second");
        Assert.True(second.IsKept);
        state = second.State;
        MessageDraft only = Assert.Single(state.Diplomacy.Drafts);
        Assert.Equal("second", only.Text);

        Assert.Equal(HumanDrafts.RecipientGone, HumanDrafts.Stage(state, true, Human, Human, "self").Refusal);
        Assert.Equal(HumanDrafts.RecipientGone, HumanDrafts.Stage(state, true, Human, new SeatId(6), "x").Refusal);
        Assert.Equal(HumanDrafts.Empty, HumanDrafts.Stage(state, true, Human, First, "   ").Refusal);
        state = DiplomacyMatches.KnockOut(state, Second);
        Assert.Equal(HumanDrafts.RecipientGone, HumanDrafts.Stage(state, true, Human, Second, "late").Refusal);

        state = HumanDrafts.Cancel(state, Human, First);
        Assert.Empty(state.Diplomacy.Drafts);

        state = HumanDrafts.Stage(state, true, Human, First, "delivered").State;
        Assert.False(HumanDrafts.Stage(state, true, Human, Second, "to-the-gone-side").IsKept);
        state = state with { Diplomacy = MessageRules.Stage(state.Diplomacy, Human, Second, "leftover") };

        (state, var sent) = HumanDrafts.Send(state, true, Human);
        Assert.Single(sent);
        Assert.Empty(HumanDrafts.Send(state, true, Human).Sent);
        SideMessage unseen = Assert.Single(MessageRules.UnseenInbound(state.Diplomacy, First));
        Assert.Equal("delivered", unseen.Text);
        Assert.Equal(state.TurnNumber, unseen.TurnNumber);
        Assert.Empty(state.Diplomacy.Drafts);
    }

    /// <summary>A match with no human seat cannot stage a message.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case, with a seat standing in for the writer, because every seat is a peer.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The refusal for a writer that is not a player, and nothing sent.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMatchWithNoHumanSeatCannotStageAMessage()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai);
        Assert.Equal(HumanDrafts.NoPlayer, HumanDrafts.Stage(state, true, Human, First, "hello").Refusal);
        Assert.Empty(HumanDrafts.Send(state, true, Human).Sent);
    }

    /// <summary>Drafts that go out with a beat carry the battle and the beat.</summary>
    /// <remarks>
    /// <para>Purpose: A message written in a battle goes out with the next beat, and the mark shows in the chat panel.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The message holds the battle and beat, and a delivery with none holds neither.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ADraftSentWithABeatCarriesTheBattleAndTheBeat()
    {
        var battle = new AgentWars.Core.Battles.BattleId("tb-1");
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai);
        state = HumanDrafts.Stage(state, true, Human, First, "in the fight").State;

        (MatchState sent, var messages) = HumanDrafts.Send(state, true, Human, (battle, 3));
        (_, var plain) = HumanDrafts.Send(HumanDrafts.Stage(sent, true, Human, First, "after").State, true, Human);

        Assert.Equal((battle, 3), (messages[0].Battle, messages[0].Beat));
        Assert.Equal((null, 0), (plain[0].Battle, plain[0].Beat));
    }

    /// <summary>With AI messages off, a player can still stage and send a message.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The draft is kept, one message is sent, and the AI seat has it unread.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void WithAiMessagesOffAPlayerCanStillStageAndSend()
    {
        MatchState state = DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai), new DiplomacySettings { AiMessages = false });
        DraftResult draft = HumanDrafts.Stage(state, true, Human, First, "hello");
        Assert.True(draft.IsKept);
        (MatchState sent, var messages) = HumanDrafts.Send(draft.State, true, Human);
        Assert.Single(messages);
        Assert.Single(MessageRules.UnseenInbound(sent.Diplomacy, First));
    }

    /// <summary>With all talk switched off, staging is refused and sending sends nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth case, with the consultation setting in place of the environment flag.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The refusal text, and a leftover draft that stays unsent.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void WithAllTalkOffStagingIsRefusedAndSendingSendsNothing()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai);
        Assert.Equal(HumanDrafts.TurnedOff, HumanDrafts.Stage(state, false, Human, First, "hello").Refusal);
        Assert.Equal("Messages are turned off.", HumanDrafts.TurnedOff);
        state = state with { Diplomacy = MessageRules.Stage(state.Diplomacy, Human, First, "leftover") };
        (MatchState after, var sent) = HumanDrafts.Send(state, false, Human);
        Assert.Empty(sent);
        Assert.Empty(MessageRules.UnseenInbound(after.Diplomacy, First));
    }

    /// <summary>The drafts of one seat can be deleted.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is opened to anyone must not keep what its player had not sent.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: Only the drafts of that seat go.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void DiscardDeletesTheDraftsOfOneSeatOnly()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Human, SeatKind.Ai);
        state = HumanDrafts.Stage(state, true, new SeatId(1), new SeatId(3), "mine").State;
        state = HumanDrafts.Stage(state, true, new SeatId(2), new SeatId(3), "theirs").State;

        MatchDiplomacy left = HumanDrafts.Discard(state, new SeatId(2)).Diplomacy;

        Assert.Equal("mine", Assert.Single(left.Drafts).Text);
    }
}
