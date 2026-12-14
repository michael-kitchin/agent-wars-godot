using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks the changes to messages, drafts and stances, and their storage.</summary>
/// <remarks>
/// <para>Purpose: Checks the changes to messages, drafts and stances, and their storage.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The cases of <c>sideMessageStore.test.ts</c> and the cases for several recipients and Public.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MessageStoreTests
{
    /// <summary>The first seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId A = new(1);

    /// <summary>The second seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId B = new(2);

    /// <summary>The third seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId C = new(3);

    /// <summary>The fourth seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId D = new(4);

    /// <summary>Threads, unseen messages and staged drafts follow the store rules.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of <c>sideMessageStore.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A thread has the last messages between two seats in order, marking seen clears the unseen list, a draft is replaced for its recipient, and sending keeps the order and the turn.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ThreadsUnseenMessagesAndDraftsFollowTheStoreRules()
    {
        MatchDiplomacy d = MatchDiplomacy.Empty;
        (d, SideMessage older) = MessageRules.AddSent(d, B, A, "older", 2);
        (d, _) = MessageRules.AddSent(d, A, B, "newer", 3);
        (d, _) = MessageRules.AddSent(d, B, C, "other", 2);

        Assert.Equal(["older", "newer"], MessageRules.Thread(d, B, A, 8).Select(message => message.Text));
        Assert.Equal(["newer"], MessageRules.Thread(d, B, A, 1).Select(message => message.Text));
        Assert.Equal([older.Id], MessageRules.UnseenInbound(d, A).Select(message => message.Id));
        d = MessageRules.MarkSeen(d, [older.Id]);
        Assert.Empty(MessageRules.UnseenInbound(d, A));
        Assert.Same(d, MessageRules.MarkSeen(d, []));

        d = MessageRules.Stage(d, A, B, "first");
        d = MessageRules.Stage(d, A, B, "second");
        d = MessageRules.Stage(d, A, C, "third");
        Assert.Equal(2, MessageRules.DraftsOf(d, A).Length);
        d = MessageRules.Cancel(d, A, C);
        (d, ImmutableArray<SideMessage> sent) = MessageRules.Send(d, [A], 4);

        SideMessage only = Assert.Single(sent);
        Assert.Equal("second", only.Text);
        Assert.Equal(4, only.TurnNumber);
        Assert.Empty(MessageRules.DraftsOf(d, A));
    }

    /// <summary>A stance is written only when it changes, and a seat cannot message itself.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A first stance changes with no previous one, the same stance changes nothing and keeps its turn, a new one reports the previous stance, and a message or stance to oneself is refused.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AStanceIsWrittenOnlyWhenItChangesAndASeatCannotMessageItself()
    {
        MatchDiplomacy d = MatchDiplomacy.Empty;
        (d, bool changed, Stance? previous) = StanceRules.Upsert(d, new SideStance(B, A, Stance.Wary, "massing", 1));
        Assert.True(changed);
        Assert.Null(previous);

        (MatchDiplomacy same, bool changedAgain, _) = StanceRules.Upsert(d, new SideStance(B, A, Stance.Wary, "massing", 2));
        Assert.False(changedAgain);
        Assert.Same(d, same);
        Assert.Equal(1, same.Stances[0].TurnNumber);

        (d, changed, previous) = StanceRules.Upsert(d, new SideStance(B, A, Stance.Hostile, "crossed", 3));
        Assert.True(changed);
        Assert.Equal(Stance.Wary, previous);
        Assert.Equal(Stance.Hostile, StanceRules.Of(d, B)[0].Stance);

        Assert.Throws<ArgumentException>(() => MessageRules.AddSent(d, B, B, "self", 1));
        Assert.Throws<ArgumentException>(() => MessageRules.Stage(d, B, B, "self"));
        Assert.Throws<ArgumentException>(() => StanceRules.Upsert(d, new SideStance(B, B, Stance.Neutral, string.Empty, 1)));
    }

    /// <summary>A smaller state replaces both tables of the file.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case, which cleared the tables for a new match, as far as a file that is written again each time allows.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Messages, drafts and stances of the first state are gone after the second is written.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ANewStateReplacesBothTablesInTheFile()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState talk = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai) with { Diplomacy = StoredStates.Talk() };
        using var folder = new TemporaryFolder();
        string path;
        using (MatchFile file = MatchFile.Create(folder.Path, TimeProvider.System))
        {
            path = file.FilePath;
            MatchTables.Initialize(file, map);
            MatchTables.Replace(file, map, talk);
            MatchTables.Replace(file, map, talk with { Diplomacy = MatchDiplomacy.Empty });
        }

        MatchDiplomacy read = MatchStateReader.Read(path, map).Diplomacy;
        Assert.Empty(read.Messages);
        Assert.Empty(read.Drafts);
        Assert.Empty(read.Stances);
    }

    /// <summary>Trust and threat are stored, and change the row.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case, without the migration of an older table.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same scores change nothing, a new trust or a cleared threat is a change, and the stances come back sorted by side.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TrustAndThreatAreStoredAndChangeTheRow()
    {
        var baseStance = new SideStance(B, A, Stance.Wary, "massing", 1) { Trust = 1, Threat = 3 };
        (MatchDiplomacy d, _, _) = StanceRules.Upsert(MatchDiplomacy.Empty, baseStance);
        Assert.Equal([1, 3], [d.Stances[0].Trust, d.Stances[0].Threat]);
        Assert.False(StanceRules.Upsert(d, baseStance).Changed);
        Assert.True(StanceRules.Upsert(d, baseStance with { Trust = 2 }).Changed);
        Assert.True(StanceRules.Upsert(d, baseStance with { Threat = null }).Changed);

        (d, _, _) = StanceRules.Upsert(d, new SideStance(C, A, Stance.Neutral, string.Empty, 1));
        (d, _, _) = StanceRules.Upsert(d, new SideStance(A, B, Stance.Cordial, "ally", 1));
        Assert.Equal([A, B, C], d.Stances.Select(stance => stance.Seat));
    }

    /// <summary>Drafts for two recipients and for Public live side by side, and each is replaced on its own.</summary>
    /// <remarks>
    /// <para>Purpose: New: a seat holds one draft for each recipient and one for Public.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three drafts stay after three are written, and writing to one replaces only that one, which then comes last.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void DraftsToTwoRecipientsAndPublicLiveSideBySide()
    {
        MatchDiplomacy d = MessageRules.Stage(MatchDiplomacy.Empty, A, B, "to b");
        d = MessageRules.Stage(d, A, C, "to c");
        d = MessageRules.Stage(d, A, null, "to all");
        d = MessageRules.Stage(d, A, C, "to c again");

        Assert.Equal(["to b", "to all", "to c again"], MessageRules.DraftsOf(d, A).Select(draft => draft.Text));
        Assert.Equal(3, d.Drafts.Length);
    }

    /// <summary>Sending the drafts of one seat leaves the drafts of the others.</summary>
    /// <remarks>
    /// <para>Purpose: New: the host sends the drafts of the seats that are Ready.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the drafts of the seat that is sent become messages, and a draft to Public becomes a message with no recipient.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void SendingOneSeatsDraftsLeavesTheOthers()
    {
        MatchDiplomacy d = MessageRules.Stage(MatchDiplomacy.Empty, A, B, "from a");
        d = MessageRules.Stage(d, A, null, "from a to all");
        d = MessageRules.Stage(d, C, B, "from c");

        (d, ImmutableArray<SideMessage> sent) = MessageRules.Send(d, [A], 7);

        Assert.Equal(["from a", "from a to all"], sent.Select(message => message.Text));
        Assert.Equal([B, null], sent.Select(message => message.To));
        Assert.Equal([1, 2], sent.Select(message => message.Id));
        Assert.Equal(["from c"], d.Drafts.Select(draft => draft.Text));
        Assert.Equal(3, MessageRules.NextId(d));
    }

    /// <summary>Public messages and drafts survive a round trip in the match file.</summary>
    /// <remarks>
    /// <para>Purpose: New: the table stores a Public recipient as its own word.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The messages, drafts and stances read back equal to what was written.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void PublicMessagesAndDraftsSurviveARoundTripInTheFile()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai) with { Diplomacy = StoredStates.Talk() };

        MatchState read = StoredStates.RoundTrip(map, state);

        Assert.Equal(state.Diplomacy.Messages, read.Diplomacy.Messages);
        Assert.Equal(state.Diplomacy.Drafts, read.Diplomacy.Drafts);
        Assert.Equal(state.Diplomacy.Stances, read.Diplomacy.Stances);
        Assert.Contains(read.Diplomacy.Messages, message => message.To is null);
        Assert.Contains(read.Diplomacy.Drafts, draft => draft.To is null);
    }

    /// <summary>A thread of two seats never holds a Public message.</summary>
    /// <remarks>
    /// <para>Purpose: New: Public is not a thread.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Public messages by either seat stay out of the thread, and the unread count of a seat ignores them.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AThreadOfTwoSeatsNeverHoldsAPublicMessage()
    {
        MatchDiplomacy d = MessageRules.AddSent(MatchDiplomacy.Empty, A, null, "to all", 1).Diplomacy;
        d = MessageRules.AddSent(d, A, B, "to b", 1).Diplomacy;
        d = MessageRules.AddSent(d, B, null, "b to all", 1).Diplomacy;

        Assert.Equal(["to b"], MessageRules.Thread(d, A, B, 10).Select(message => message.Text));
        Assert.Equal(1, MessageRules.UnreadCount(d, B));
        Assert.Equal(0, MessageRules.UnreadCount(d, A));
    }

    /// <summary>Marking AI-to-AI messages seen leaves the messages with a human unread.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>markAiToAiSideMessagesSeen</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only an unseen message between two seats that are not human is marked.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void MarkAiToAiSeenLeavesMessagesWithAHumanUnread()
    {
        MatchDiplomacy d = MessageRules.AddSent(MatchDiplomacy.Empty, B, C, "ai to ai", 1).Diplomacy;
        d = MessageRules.AddSent(d, B, A, "ai to human", 1).Diplomacy;
        d = MessageRules.AddSent(d, A, C, "human to ai", 1).Diplomacy;
        d = MessageRules.AddSent(d, B, null, "ai to all", 1).Diplomacy;

        d = MessageRules.MarkAiToAiSeen(d, seat => seat == A);

        Assert.Equal([true, false, false, false], d.Messages.Select(message => message.IsSeen));
    }

    /// <summary>A commander reads nothing of other sides, and nothing sent to Public.</summary>
    /// <remarks>
    /// <para>Purpose: New: the commander's view carries the whole state, so the type that prompts read must filter it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the messages to or from the seat, and only its own stances.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ACommanderReadsNothingOfOtherSidesOrPublic()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);
        MatchDiplomacy d = MessageRules.AddSent(MatchDiplomacy.Empty, A, B, "a to b", 1).Diplomacy;
        d = MessageRules.AddSent(d, C, D, "c to d", 1).Diplomacy;
        d = MessageRules.AddSent(d, C, null, "c to all", 1).Diplomacy;
        d = MessageRules.AddSent(d, B, A, "b to a", 2).Diplomacy;
        d = StanceRules.Upsert(d, new SideStance(B, A, Stance.Wary, "x", 1)).Diplomacy;
        d = StanceRules.Upsert(d, new SideStance(C, D, Stance.Friendly, "y", 1)).Diplomacy;
        state = state with { Diplomacy = d };

        CommanderDiplomacy forB = CommanderDiplomacy.For(state, state.Seats[1].Id);

        Assert.Equal(["a to b", "b to a"], forB.Messages.Select(message => message.Text));
        Assert.Equal([Stance.Wary], forB.Stances.Select(stance => stance.Stance));
        Assert.Equal(["c to d"], CommanderDiplomacy.For(state, state.Seats[3].Id).Messages.Select(message => message.Text));
    }

}
