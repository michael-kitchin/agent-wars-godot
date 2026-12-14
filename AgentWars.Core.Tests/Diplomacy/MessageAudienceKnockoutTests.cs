using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Tests who may write to whom when a human is knocked out.</summary>
/// <remarks>
/// <para>Purpose: Proves every row of the table of senders: an active human, and a knocked-out human with the option off and on and with another human still playing or not, for two and three humans.</para>
/// <para>When to use: Run with the Diplomacy tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MessageAudienceKnockoutTests
{
    /// <summary>Makes a match with the given kinds and knocks out the named seats.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: At the start of a case.</para>
    /// <para>Expected outcome: A state whose option for knocked-out humans is as given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="option">The option for knocked-out humans.</param>
    /// <param name="fallen">The numbers of the seats that are knocked out.</param>
    /// <param name="kinds">The kinds of the seats.</param>
    private static MatchState Match(bool option, int[] fallen, params SeatKind[] kinds)
    {
        MatchState state = DiplomacyMatches.With(DiplomacyMatches.Match(kinds), new DiplomacySettings { KnockedOutMayMessage = option });
        foreach (int number in fallen)
        {
            state = DiplomacyMatches.KnockOut(state, new SeatId(number));
        }

        return state;
    }

    /// <summary>Lists the numbers of the recipients of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: In the cases below.</para>
    /// <para>Expected outcome: The seat numbers in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="sender">The sender's number.</param>
    private static int[] Recipients(MatchState state, int sender) =>
        [.. MessageAudience.Recipients(state, new SeatId(sender)).Select(seat => seat.Number)];

    /// <summary>An active human reaches every active side, and knocked-out humans only while the option is on.</summary>
    /// <remarks>
    /// <para>Purpose: The first row of the table, with three humans and an AI, one human out.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Seat 3 is a recipient only with the option on, and Public is allowed in both cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnActiveHumanReachesAKnockedOutHumanOnlyWithTheOptionOn()
    {
        MatchState off = Match(false, [3], SeatKind.Human, SeatKind.Human, SeatKind.Human, SeatKind.Ai);
        MatchState on = Match(true, [3], SeatKind.Human, SeatKind.Human, SeatKind.Human, SeatKind.Ai);

        Assert.Equal([2, 4], Recipients(off, 1));
        Assert.Equal([2, 3, 4], Recipients(on, 1));
        Assert.True(MessageAudience.MayWriteTo(off, new SeatId(1), null));
        Assert.True(MessageAudience.MayWriteTo(on, new SeatId(1), new SeatId(3)));
        Assert.False(MessageAudience.MayWriteTo(off, new SeatId(1), new SeatId(3)));
    }

    /// <summary>Public needs another human that can read it.</summary>
    /// <remarks>
    /// <para>Purpose: A human reader of Public is an active one, or a knocked-out one while the option is on.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: With the other human out and the option off, Public is refused. With the option on it is allowed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PublicNeedsAnotherHumanThatCanReadIt()
    {
        MatchState off = Match(false, [2], SeatKind.Human, SeatKind.Human, SeatKind.Ai);
        MatchState on = Match(true, [2], SeatKind.Human, SeatKind.Human, SeatKind.Ai);

        Assert.False(MessageAudience.MayWriteTo(off, new SeatId(1), null));
        Assert.True(MessageAudience.MayWriteTo(on, new SeatId(1), null));
    }

    /// <summary>A knocked-out human writes to humans only, while the option is on and another human plays.</summary>
    /// <remarks>
    /// <para>Purpose: The second row of the table, with two and three humans.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The knocked-out human reaches Public and the other humans, never an AI commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockedOutHumanWritesToHumansOnlyWhileTheOptionIsOnAndAnotherPlays()
    {
        MatchState two = Match(true, [2], SeatKind.Human, SeatKind.Human, SeatKind.Ai);
        MatchState three = Match(true, [3], SeatKind.Human, SeatKind.Human, SeatKind.Human, SeatKind.Ai);

        Assert.Equal([1], Recipients(two, 2));
        Assert.True(MessageAudience.MayWriteTo(two, new SeatId(2), null));
        Assert.False(MessageAudience.MayWriteTo(two, new SeatId(2), new SeatId(3)));
        Assert.Equal([1, 2], Recipients(three, 3));
        Assert.True(MessageAudience.MayWriteTo(three, new SeatId(3), new SeatId(2)));
        Assert.False(MessageAudience.MayWriteTo(three, new SeatId(3), new SeatId(4)));
    }

    /// <summary>A knocked-out human with the option off writes to nobody.</summary>
    /// <remarks>
    /// <para>Purpose: The third row of the table.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: No recipient and no Public.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockedOutHumanWithTheOptionOffWritesToNobody()
    {
        MatchState state = Match(false, [2], SeatKind.Human, SeatKind.Human, SeatKind.Human, SeatKind.Ai);

        Assert.False(MessageAudience.MayWrite(state, new SeatId(2)));
        Assert.Empty(Recipients(state, 2));
        Assert.False(MessageAudience.MayWriteTo(state, new SeatId(2), null));
    }

    /// <summary>When the last human is knocked out, nobody writes and every draft is deleted.</summary>
    /// <remarks>
    /// <para>Purpose: The fourth row of the table, and the pruning at the end of a turn.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: With the option on and no human playing, nobody may write, and a prune removes the drafts that were left. A vacant but active human still counts as playing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WhenTheLastHumanIsKnockedOutNobodyWritesAndPruneDeletesEveryDraft()
    {
        MatchState playing = Match(true, [2], SeatKind.Human, SeatKind.Human, SeatKind.Ai);
        playing = playing with { Diplomacy = playing.Diplomacy with { Drafts = [new MessageDraft(new SeatId(2), new SeatId(1), "from the fallen"), new MessageDraft(new SeatId(2), new SeatId(3), "to an AI")] } };
        MatchState last = DiplomacyMatches.KnockOut(playing, new SeatId(1));

        Assert.Equal(["from the fallen"], HumanDrafts.Prune(playing).Diplomacy.Drafts.Select(draft => draft.Text));
        Assert.False(MessageAudience.MayWrite(last, new SeatId(1)));
        Assert.False(MessageAudience.MayWrite(last, new SeatId(2)));
        Assert.Empty(HumanDrafts.Prune(last).Diplomacy.Drafts);
    }

    /// <summary>Nobody writes after the match has ended, and the view says so.</summary>
    /// <remarks>
    /// <para>Purpose: The end of the match closes every channel.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: No seat may write, and the view of a seat offers nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NobodyWritesAfterTheMatchHasEnded()
    {
        MatchState ended = Match(true, [], SeatKind.Human, SeatKind.Human, SeatKind.Ai) with { Phase = MatchPhase.Ended };

        Assert.False(MessageAudience.MayWrite(ended, new SeatId(1)));
        Assert.Empty(Recipients(ended, 1));
        Assert.False(SeatDiplomacyProjection.For(ended, new SeatId(1)).CanWritePublic);
    }
}
