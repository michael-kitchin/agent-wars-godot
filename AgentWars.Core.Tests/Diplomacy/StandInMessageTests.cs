using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Tests the messages of a seat that the stand-in commander plays: their marks, who may read them, and what the stand-in itself holds.</summary>
/// <remarks>
/// <para>Purpose: Proves that the stand-in counts as human for other people's reading rights, that its history holds only what carries its mark, that the player reads everything, and that the player's unsent messages stay while the stand-in plays.</para>
/// <para>When to use: Run it after a change to message visibility, to the audience table, or to how a message is stored.</para>
/// <para>Expected outcome: Each test passes. Each asserts one outcome.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StandInMessageTests
{
    /// <summary>The first seat.</summary>
    private static readonly SeatId One = new(1);

    /// <summary>The second seat.</summary>
    private static readonly SeatId Two = new(2);

    /// <summary>The third seat.</summary>
    private static readonly SeatId Three = new(3);

    /// <summary>The fourth seat, an AI seat.</summary>
    private static readonly SeatId Four = new(4);

    /// <summary>The doctrine of the stand-in.</summary>
    private static readonly SeatDoctrine Doctrine = new(DoctrineChoice.Balanced, AgentWars.Core.Seats.Doctrine.Balanced);

    /// <summary>Makes a match of three human seats and one AI seat.</summary>
    private static MatchState Match() => DiplomacyMatches.Match(SeatKind.Human, SeatKind.Human, SeatKind.Human, SeatKind.Ai);

    /// <summary>Adds a stored message with the given marks.</summary>
    private static MatchState Said(MatchState state, SeatId from, SeatId? to, string text, bool fromStandIn = false, bool toStandIn = false)
    {
        (MatchDiplomacy diplomacy, SideMessage added) = MessageRules.AddSent(state.Diplomacy, from, to, text, 1);
        SideMessage marked = added with { FromStandIn = fromStandIn, ToStandIn = toStandIn };
        return state with { Diplomacy = diplomacy with { Messages = [.. diplomacy.Messages.Select(message => message.Id == marked.Id ? marked : message)] } };
    }

    /// <summary>Reads the texts of a list of messages.</summary>
    private static string[] Texts(IEnumerable<SideMessage> messages) => [.. messages.Select(message => message.Text)];

    /// <summary>A message to a stand-in seat carries the recipient's mark, and a message that it sends carries the sender's.</summary>
    [Fact]
    public void AStoredMessageCarriesTheMarkOfWhoPlaysEachSeat()
    {
        MatchState away = SeatHandover.ToStandIn(Match(), One, Doctrine);
        (MatchDiplomacy diplomacy, SideMessage toIt) = MessageRules.AddSent(away.Diplomacy, Two, One, "to it", 2);
        (diplomacy, SideMessage fromIt) = MessageRules.AddSent(diplomacy, One, Four, "from it", 2);

        (MatchDiplomacy marked, ImmutableArray<SideMessage> stamped) = StandInMessages.Stamp(away, diplomacy, [toIt, fromIt]);

        Assert.Equal([(false, true), (true, false)], stamped.Select(message => (message.FromStandIn, message.ToStandIn)).ToArray());
        Assert.Equal(stamped, marked.Messages);
    }

    /// <summary>What the stand-in says in its talk is stored with its mark, as is what an AI side says to it.</summary>
    [Fact]
    public void WhatTheStandInSaysInItsTalkIsStoredMarked()
    {
        MatchState away = SeatHandover.ToStandIn(Match(), One, Doctrine);
        ImmutableSortedDictionary<int, TalkResult> results = ImmutableSortedDictionary<int, TalkResult>.Empty
            .Add(1, TalkResult.Spoke(new ParsedTalkReply([new TalkMessage(Four, "from the stand-in")], [], [], 0), 0))
            .Add(4, TalkResult.Spoke(new ParsedTalkReply([new TalkMessage(One, "to the stand-in")], [], [], 0), 0));

        TalkStored stored = TalkResults.Store(StoredStates.Map("western_europe"), away, 1, results, new SeededRandomSources());

        Assert.Equal([("from the stand-in", true, false), ("to the stand-in", false, true)], stored.State.Diplomacy.Messages.Select(message => (message.Text, message.FromStandIn, message.ToStandIn)).ToArray());
    }

    /// <summary>What the stand-in says in a battle's talk is stored with its mark, though a battle's talk stores no agreement.</summary>
    [Fact]
    public void WhatTheStandInSaysInABattlesTalkIsStoredMarked()
    {
        MatchState away = SeatHandover.ToStandIn(Match(), One, Doctrine);
        ImmutableSortedDictionary<int, TalkResult> results = ImmutableSortedDictionary<int, TalkResult>.Empty
            .Add(1, TalkResult.Spoke(new ParsedTalkReply([new TalkMessage(Four, "from the stand-in")], [], [], 0), 0))
            .Add(4, TalkResult.Spoke(new ParsedTalkReply([new TalkMessage(One, "to the stand-in")], [], [], 0), 0));

        TalkStored stored = TalkResults.Store(StoredStates.Map("western_europe"), away, 1, results, new SeededRandomSources(), (new BattleId("battle-1"), 2));

        Assert.Equal([("from the stand-in", true, false), ("to the stand-in", false, true)], stored.State.Diplomacy.Messages.Select(message => (message.Text, message.FromStandIn, message.ToStandIn)).ToArray());
    }

    /// <summary>A human's message to a stand-in seat is stored with the mark when it goes out.</summary>
    [Fact]
    public void ADraftSentToAStandInSeatIsMarked()
    {
        MatchState away = SeatHandover.ToStandIn(Match(), One, Doctrine);
        MatchState staged = HumanDrafts.Stage(away, true, Two, One, "hello").State;

        (MatchState state, ImmutableArray<SideMessage> sent) = HumanDrafts.Send(staged, true, Two);

        Assert.Equal((true, true), (Assert.Single(sent).ToStandIn, Assert.Single(state.Diplomacy.Messages).ToStandIn));
    }

    /// <summary>No mark is set when nobody is played by the stand-in.</summary>
    [Fact]
    public void AMessageBetweenPeopleHasNoMark()
    {
        MatchState staged = HumanDrafts.Stage(Match(), true, Two, One, "hello").State;

        (_, ImmutableArray<SideMessage> sent) = HumanDrafts.Send(staged, true, Two);

        Assert.Equal((false, false), (Assert.Single(sent).FromStandIn, sent[0].ToStandIn));
    }

    /// <summary>The player's unsent messages are neither sent nor deleted while the stand-in plays.</summary>
    [Fact]
    public void TheUnsentMessagesOfAStandInSeatStayUnsentAndUndeleted()
    {
        MatchState staged = HumanDrafts.Stage(Match(), true, One, Two, "later").State;
        MatchState away = SeatHandover.ToStandIn(staged, One, Doctrine);

        (MatchState sentState, ImmutableArray<SideMessage> sent) = HumanDrafts.Send(away, true, One);
        MatchState pruned = HumanDrafts.Prune(sentState);

        Assert.Empty(sent);
        Assert.Equal("later", Assert.Single(pruned.Diplomacy.Drafts).Text);
        Assert.Equal("later", Assert.Single(SeatHandover.FromStandIn(pruned, One).Diplomacy.Drafts).Text);
    }

    /// <summary>The drafts of an ordinary AI seat are still deleted, because it may not write them.</summary>
    [Fact]
    public void ADraftOfAnOrdinaryAiSeatIsStillPruned()
    {
        MatchState match = Match();
        MatchState drafted = match with { Diplomacy = match.Diplomacy with { Drafts = [new MessageDraft(Four, One, "never")] } };

        Assert.Empty(HumanDrafts.Prune(drafted).Diplomacy.Drafts);
    }

    /// <summary>A line between two handed-over seats is hidden from another player, as a line between two people is.</summary>
    [Fact]
    public void ALineBetweenTwoStandInSeatsIsHiddenFromAnotherPlayer()
    {
        MatchState away = SeatHandover.ToStandIn(SeatHandover.ToStandIn(Match(), One, Doctrine), Two, Doctrine);
        away = Said(away, One, Two, "marked", fromStandIn: true, toStandIn: true);
        away = Said(away, Two, One, "earlier, from the people");

        Assert.Empty(MessageVisibility.VisibleTo(away, MessageReader.Player, Three));
    }

    /// <summary>A line between two ordinary AI seats stays readable, as the rule has always been.</summary>
    [Fact]
    public void ALineBetweenTwoOrdinaryAiSeatsIsStillReadable()
    {
        MatchState two = SeatHandover.ToAi(Match(), One);
        two = Said(two, One, Four, "ai to ai");

        Assert.Equal(["ai to ai"], Texts(MessageVisibility.VisibleTo(two, MessageReader.Player, Three)));
    }

    /// <summary>A line between a stand-in seat and an AI side is hidden from another player, because the stand-in counts as human.</summary>
    [Fact]
    public void ALineBetweenAStandInSeatAndAnAiSideIsHiddenFromAnotherPlayer()
    {
        MatchState away = Said(SeatHandover.ToStandIn(Match(), One, Doctrine), Four, One, "to the stand-in", toStandIn: true);

        Assert.Empty(MessageVisibility.VisibleTo(away, MessageReader.Player, Three));
    }

    /// <summary>The player reads every line that the seat sent or received, the stand-in's included, and Public.</summary>
    [Fact]
    public void ThePlayerReadsEverythingItsSeatSentOrReceived()
    {
        MatchState away = SeatHandover.ToStandIn(Match(), One, Doctrine);
        away = Said(away, Two, One, "from a person");
        away = Said(away, One, Four, "from the stand-in", fromStandIn: true);
        away = Said(away, Four, One, "to the stand-in", toStandIn: true);
        away = Said(away, Two, null, "public");

        Assert.Equal(["from a person", "from the stand-in", "to the stand-in", "public"], Texts(MessageVisibility.VisibleTo(away, MessageReader.Player, One)));
    }

    /// <summary>The stand-in's history holds only the lines with its mark, and no Public, earlier or human line.</summary>
    [Fact]
    public void TheStandInsHistoryHoldsOnlyWhatCarriesItsMark()
    {
        MatchState away = SeatHandover.ToStandIn(Match(), One, Doctrine);
        away = Said(away, Four, One, "earlier, to the player");
        away = Said(away, One, Four, "earlier, from the player");
        away = Said(away, Two, null, "public");
        away = Said(away, Two, One, "a person's line to the stand-in", toStandIn: true);
        away = Said(away, Four, One, "to the stand-in", toStandIn: true);
        away = Said(away, One, Four, "from the stand-in", fromStandIn: true);

        Assert.Equal(["to the stand-in", "from the stand-in"], Texts(CommanderDiplomacy.For(away, One).Messages));
    }

    /// <summary>A seat that is not played by the stand-in keeps all its lines, which include the ones it sent as a player.</summary>
    [Fact]
    public void ARecoveredSeatsCommanderHistoryIsWholeAgain()
    {
        MatchState away = Said(SeatHandover.ToStandIn(Match(), One, Doctrine), One, Four, "from the player", fromStandIn: false);
        MatchState back = SeatHandover.FromStandIn(away, One);

        Assert.Equal(["from the player"], Texts(CommanderDiplomacy.For(back, One).Messages));
    }

    /// <summary>The prompt's threads of the stand-in hold the same lines as its history.</summary>
    [Fact]
    public void TheStandInsPromptThreadsLeaveOutTheEarlierLines()
    {
        MatchState away = SeatHandover.ToStandIn(Match(), One, Doctrine);
        away = Said(away, Four, One, "earlier, to the player");
        away = Said(away, Four, One, "to the stand-in", toStandIn: true);

        ImmutableArray<TalkThread> threads = TalkSides.Threads(away, One, true);

        Assert.Equal(["to the stand-in"], threads.Single(thread => thread.SideCode == away.Seats[3].Code.ToString()).Lines.Select(line => line.Text).ToArray());
    }

    /// <summary>Another person may write to a stand-in seat, and Public still has its readers when only stand-in seats are left.</summary>
    [Fact]
    public void PublicStillHasReadersWhenOnlyStandInSeatsAreLeft()
    {
        MatchState away = SeatHandover.ToStandIn(SeatHandover.ToStandIn(Match(), Two, Doctrine), Three, Doctrine);

        Assert.True(MessageAudience.MayWriteTo(away, One, null));
        Assert.True(MessageAudience.MayWriteTo(away, One, Two));
    }

    /// <summary>A stand-in seat cannot write as a person: the stand-in speaks through the talk of an AI commander.</summary>
    [Fact]
    public void AStandInSeatMayNotWriteDraftsAsAPerson()
    {
        MatchState away = SeatHandover.ToStandIn(Match(), One, Doctrine);

        Assert.False(MessageAudience.MayWrite(away, One));
    }
}
