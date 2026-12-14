using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Diplomacy;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Talk;

/// <summary>Tests how the limits and the message mode change what a round of talks stores.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's <c>talkRoundPersistence</c> about agreements, notes and AI messages turned off, and adds one about a fault in one seat.</para>
/// <para>When to use: Run with the Talk tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TalkStoringTests
{
    /// <summary>The map of the cases.</summary>
    /// <remarks>
    /// <para>Purpose: Zone codes and the recording need one.</para>
    /// <para>When to use: In every case.</para>
    /// <para>Expected outcome: The Western Europe map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GameMap Map = StoredStates.Map("western_europe");

    /// <summary>Builds a reply of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: In every case.</para>
    /// <para>Expected outcome: A result that spoke, with no drops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="to">The seat that the message goes to.</param>
    /// <param name="text">The text of the message.</param>
    /// <param name="stances">The stances.</param>
    /// <param name="agreements">The agreement entries.</param>
    private static TalkResult Spoke(SeatId to, string text, ImmutableArray<TalkStance> stances, params OfferedAgreement[] agreements) =>
        TalkResult.Spoke(new ParsedTalkReply([new TalkMessage(to, text)], stances, [.. agreements], 0), 0);

    /// <summary>Stores the reply of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: In every case with one speaker.</para>
    /// <para>Expected outcome: What the round stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state before the round.</param>
    /// <param name="turn">The turn of the round.</param>
    /// <param name="seat">The seat that spoke.</param>
    /// <param name="result">What it said.</param>
    private static TalkStored Store(MatchState state, int turn, SeatId seat, TalkResult result) =>
        TalkResults.Store(Map, state with { TurnNumber = turn }, turn, ImmutableSortedDictionary<int, TalkResult>.Empty.Add(seat.Number, result), new ListedSources([0.5]));

    /// <summary>Starts a match in which each side may hold one non-aggression agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Two offers of that kind in one reply go over the limit.</para>
    /// <para>When to use: In the cases about limits.</para>
    /// <para>Expected outcome: One human and two AI seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState Exclusive() => DiplomacyMatches.With(
        DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai),
        new DiplomacySettings { Agreements = AgreementOptionsText.UnlimitedOptions with { NonAggression = AgreementAllowance.Exclusive } });

    /// <summary>A round notes what the limits left out, keeps the note while the seat is silent, and clears it on its next reply.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name. The next prompt shows the note, so it must not outlive the next reply.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: One agreement and a note with one entry, the same note after the other seat spoke, and none after the seat spoke again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANoteAboutLimitsStaysUntilItsSeatSpeaksAgain()
    {
        SeatId human = RecordingTalk.Human, own = RecordingTalk.Own, other = RecordingTalk.Other;
        OfferedAgreement first = RecordingTalk.Entry();

        MatchState two = Store(Exclusive(), 4, own, Spoke(human, "Two.", [], first, first with { With = human })).State;
        MatchState otherSpoke = Store(two, 5, other, Spoke(human, "The other seat.", [])).State;
        MatchState quiet = Store(otherSpoke, 6, own, Spoke(human, "Quiet.", [])).State;

        Assert.Single(two.Diplomacy.Agreements);
        Assert.Single(AgreementLimitNotes.Of(two.Diplomacy, own)!.Entries);
        Assert.Equal(4, AgreementLimitNotes.Of(otherSpoke.Diplomacy, own)?.TurnNumber);
        Assert.Null(AgreementLimitNotes.Of(quiet.Diplomacy, own));
    }

    /// <summary>A round that ends after AI messages were turned off keeps only what concerns the human.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two cases of the reference about a round that finishes with AI messages off.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The message and the stance toward the human are stored. Those toward the other AI, the agreement and any note are not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithAiMessagesOffOnlyWhatConcernsTheHumanIsStored()
    {
        SeatId human = RecordingTalk.Human, own = RecordingTalk.Own, other = RecordingTalk.Other;
        MatchState off = DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai), new DiplomacySettings { AiMessages = false });
        var reply = new ParsedTalkReply(
            [new TalkMessage(human, "To you."), new TalkMessage(other, "To the other AI.")],
            [new TalkStance(human, Stance.Wary, "Massing.", 1, 3), new TalkStance(other, Stance.Wary, "Massing.", 1, 3)],
            [RecordingTalk.Entry()],
            0);

        TalkStored stored = Store(off, 4, own, TalkResult.Spoke(reply, 0));

        Assert.Equal([human], stored.Sent[own.Number].Select(message => message.To!.Value));
        Assert.Equal([human], stored.State.Diplomacy.Stances.Select(stance => stance.Toward));
        Assert.Empty(stored.State.Diplomacy.Agreements);
        Assert.Empty(stored.Recorded);
        Assert.Null(AgreementLimitNotes.Of(stored.State.Diplomacy, own));
    }

    /// <summary>With AI messages off and the only human out, nothing is stored.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the last case of the reference: nobody is left that the seat may write to.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The state is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithAiMessagesOffAndTheHumanOutNothingIsStored()
    {
        MatchState off = DiplomacyMatches.KnockOut(DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai), new DiplomacySettings { AiMessages = false }), RecordingTalk.Human);

        TalkStored stored = Store(off, 4, RecordingTalk.Own, Spoke(RecordingTalk.Other, "Hello.", [new TalkStance(RecordingTalk.Other, Stance.Wary, "Massing.", 1, 3)]));

        Assert.Empty(stored.Sent);
        Assert.Empty(stored.State.Diplomacy.Messages);
        Assert.Empty(stored.State.Diplomacy.Stances);
    }

    /// <summary>A fault while the reply of one seat is stored costs only that seat its talk.</summary>
    /// <remarks>
    /// <para>Purpose: One bad reply must not cost the others theirs. The limits draw a random number, and the empty source throws when it is asked for one.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Nothing of the faulty seat is stored, not even the message that came before the fault, and the message of the other seat is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFaultInOneSeatKeepsTheResultsOfTheOthers()
    {
        OfferedAgreement first = RecordingTalk.Entry();
        ImmutableSortedDictionary<int, TalkResult> results = ImmutableSortedDictionary<int, TalkResult>.Empty
            .Add(2, Spoke(RecordingTalk.Human, "Lost.", [], first, first with { With = RecordingTalk.Human }))
            .Add(3, Spoke(RecordingTalk.Human, "Kept.", []));

        TalkStored stored = TalkResults.Store(Map, Exclusive(), 4, results, new ListedSources([]));

        Assert.Equal(["Kept."], stored.State.Diplomacy.Messages.Select(message => message.Text));
        Assert.Equal([3], stored.Sent.Keys);
        Assert.Empty(stored.State.Diplomacy.Agreements);
    }
}
