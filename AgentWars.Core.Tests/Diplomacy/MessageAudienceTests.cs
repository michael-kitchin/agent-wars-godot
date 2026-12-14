using AgentWars.Core.Diplomacy;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Tests who may write to whom, with three humans and two AI seats.</summary>
/// <remarks>
/// <para>Purpose: Proves the table of the draft rules for several humans, and ports the cases of the reference's message handler that do not need a window: a recipient who falls leaves the list, a player can write with AI messages off, a non-player cannot write, and a bad cancel leaves a draft.</para>
/// <para>When to use: Run with the Diplomacy tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MessageAudienceTests
{
    /// <summary>The first human.</summary>
    private static readonly SeatId One = new(1);

    /// <summary>The second human.</summary>
    private static readonly SeatId Two = new(2);

    /// <summary>The third human.</summary>
    private static readonly SeatId Three = new(3);

    /// <summary>The first AI seat.</summary>
    private static readonly SeatId Four = new(4);

    /// <summary>The second AI seat.</summary>
    private static readonly SeatId Five = new(5);

    /// <summary>Makes the match of the cases.</summary>
    /// <remarks>
    /// <para>Purpose: Three humans and two AI seats, on a map that takes five sides.</para>
    /// <para>When to use: At the start of a case.</para>
    /// <para>Expected outcome: The opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState Match() =>
        StoredStates.Start("eastern_europe", StoredStates.Settings(false), 4242, [new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai), new SeatRequest(SeatKind.Ai)]);

    /// <summary>Each human may write to every other side and to Public.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the rows of the table for a match with several humans.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Humans and AI seats are recipients, the sender is not, and Public is allowed. An AI seat may write to no one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryHumanMayWriteToEveryOtherSideAndToPublic()
    {
        MatchState state = Match();

        Assert.Equal([Two, Three, Four, Five], MessageAudience.Recipients(state, One));
        Assert.True(MessageAudience.MayWriteTo(state, One, Two));
        Assert.True(MessageAudience.MayWriteTo(state, One, Four));
        Assert.True(MessageAudience.MayWriteTo(state, One, null));
        Assert.False(MessageAudience.MayWriteTo(state, One, One));
        Assert.False(MessageAudience.MayWriteTo(state, One, new SeatId(6)));
        Assert.Empty(MessageAudience.Recipients(state, Four));
        Assert.False(MessageAudience.MayWriteTo(state, Four, One));
    }

    /// <summary>Public needs another human, and a side that falls leaves the list.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that a knocked-out side leaves the recipient list, and the Public row of the table.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A match of one human has no Public. A fallen side is no recipient, and a fallen human sender may write no more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PublicNeedsAnotherHumanAndAFallenSideLeavesTheList()
    {
        MatchState alone = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchState fallen = DiplomacyMatches.KnockOut(DiplomacyMatches.KnockOut(Match(), Five), Three);

        Assert.False(MessageAudience.MayWriteTo(alone, One, null));
        Assert.True(MessageAudience.MayWriteTo(alone, One, new SeatId(2)));
        Assert.Equal([Two, Four], MessageAudience.Recipients(fallen, One));
        Assert.False(MessageAudience.MayWriteTo(fallen, One, Five));
        Assert.False(MessageAudience.MayWrite(fallen, Three));
        Assert.Empty(MessageAudience.Recipients(fallen, Three));
    }

    /// <summary>Drafts to humans, to Public and to AI seats are kept apart and replaced one by one.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the refusals of the table and that a new draft to a recipient replaces the old one.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Each refusal has its frozen text. Text of 300 characters is cut to 280, a null text is empty, and the draft to Public is separate from the one to a seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DraftsFollowTheTableAndAreReplacedOneByOne()
    {
        MatchState state = Match();

        Assert.Equal(HumanDrafts.NoPlayer, HumanDrafts.Stage(state, true, Four, One, "hello").Refusal);
        Assert.Equal(HumanDrafts.RecipientGone, HumanDrafts.Stage(state, true, One, One, "hello").Refusal);
        Assert.Equal(HumanDrafts.RecipientGone, HumanDrafts.Stage(state, true, One, new SeatId(6), "hello").Refusal);
        Assert.Equal(HumanDrafts.Empty, HumanDrafts.Stage(state, true, One, Two, "  \n ").Refusal);
        Assert.Equal(HumanDrafts.Empty, HumanDrafts.Stage(state, true, One, Two, null).Refusal);
        state = HumanDrafts.Stage(state, true, One, Two, new string('x', 300)).State;
        state = HumanDrafts.Stage(state, true, One, null, "To everyone.").State;
        state = HumanDrafts.Stage(state, true, One, Two, "Replaced.").State;

        Assert.Equal(["Replaced.", "To everyone."], state.Diplomacy.Drafts.Select(draft => draft.Text).Order(StringComparer.Ordinal));
        Assert.Equal(280, HumanDrafts.Stage(Match(), true, One, Two, new string('x', 300)).State.Diplomacy.Drafts[0].Text.Length);
    }

    /// <summary>A player can write with AI messages off, and a bad cancel leaves the draft.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cases that human messages do not depend on the option for AI messages, and that cancelling a draft that is not there changes nothing.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The draft is kept with the option off. A cancel for another recipient, for Public and by a non-player leaves it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHumanWritesWithAiMessagesOffAndABadCancelLeavesTheDraft()
    {
        MatchState state = DiplomacyMatches.With(Match(), new DiplomacySettings { AiMessages = false });
        state = HumanDrafts.Stage(state, true, One, Four, "keep").State;

        MatchState other = HumanDrafts.Cancel(state, One, Five);
        MatchState publicCancel = HumanDrafts.Cancel(state, One, null);
        MatchState stranger = HumanDrafts.Cancel(state, Four, Four);

        Assert.Single(state.Diplomacy.Drafts);
        Assert.Same(state.Diplomacy.Drafts[0], other.Diplomacy.Drafts[0]);
        Assert.Single(publicCancel.Diplomacy.Drafts);
        Assert.Single(stranger.Diplomacy.Drafts);
        Assert.Empty(HumanDrafts.Cancel(state, One, Four).Diplomacy.Drafts);
    }

    /// <summary>Sending delivers a seat's drafts in order and drops those that cannot go out.</summary>
    /// <remarks>
    /// <para>Purpose: Proves delivery for several humans, with a draft to a side that fell and one to Public after the other humans are gone.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The drafts to sides that are in go out in the order written, with Public as a message to no one in particular. The draft to the fallen side is deleted. After the pruning no draft is left that cannot go out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SendingDeliversInOrderAndPruningDeletesWhatCannotGoOut()
    {
        MatchState state = Match();
        state = HumanDrafts.Stage(state, true, One, Four, "to four").State;
        state = HumanDrafts.Stage(state, true, One, null, "to all").State;
        state = HumanDrafts.Stage(state, true, One, Five, "to five").State;
        state = HumanDrafts.Stage(state, true, Two, Five, "two to five").State;
        MatchState fallen = DiplomacyMatches.KnockOut(state, Five);

        (MatchState sent, var messages) = HumanDrafts.Send(fallen, true, One);
        MatchState pruned = HumanDrafts.Prune(sent);

        Assert.Equal(["to four", "to all"], messages.Select(message => message.Text));
        Assert.Null(messages[1].To);
        Assert.Equal(["two to five"], sent.Diplomacy.Drafts.Select(draft => draft.Text));
        Assert.Empty(pruned.Diplomacy.Drafts);
        Assert.Same(state, HumanDrafts.Prune(state));
    }
}
