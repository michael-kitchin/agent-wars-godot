using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Diplomacy;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Talk;

/// <summary>Tests what a talk stores and reads in matches with several humans and with five other sides.</summary>
/// <remarks>
/// <para>Purpose: No golden match has more than one human or more than three other sides. These cases build the states and prove who may be spoken to, what is stored, and what each human may read afterward.</para>
/// <para>When to use: Run with the Talk tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeveralHumansTalkTests
{
    /// <summary>Makes a reply with the given messages.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: In the cases below.</para>
    /// <para>Expected outcome: A result of a seat that spoke and nothing else.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The recipient's number and the text of each message.</param>
    private static TalkResult Says(params (int To, string Text)[] lines) =>
        TalkResult.Spoke(new ParsedTalkReply([.. lines.Select(line => new TalkMessage(new SeatId(line.To), line.Text))], [], [], 0), 0);

    /// <summary>With AI messages off, an AI writes only to the humans who are in the match.</summary>
    /// <remarks>
    /// <para>Purpose: Two humans and two AI seats: the talk of one AI may reach both humans and not the other AI.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The talk prompt names two addressable seats, and its system text says that they are the only sides. The messages to the humans are stored, in order, and the one to the AI is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithAiMessagesOffAnAiWritesOnlyToHumansAndNamesThem()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Human, SeatKind.Human, SeatKind.Ai, SeatKind.Ai), new DiplomacySettings { AiMessages = false });

        TalkPromptRead read = TalkPromptReader.Read(map, state, new SeatId(3));
        TalkStored stored = TalkResults.Store(map, state, 1, ImmutableSortedDictionary<int, TalkResult>.Empty.Add(3, Says((2, "To two."), (4, "To the AI."), (1, "To one."))), new ListedSources([]));

        Assert.Equal([1, 2], read.Addressable.Select(seat => seat.Number));
        string named = string.Join(", ", state.Seats.Take(2).Select(seat => $"{seat.Home.DisplayName} ({seat.Code})"));
        Assert.Contains($"- Send one short message to each of these sides: {named}. In this match, those are the only sides you can exchange messages with.", TalkSystemText.Build(read.Input), StringComparison.Ordinal);
        Assert.Equal(["To two.", "To one."], stored.Sent[3].Select(message => message.Text));
    }

    /// <summary>With one human the talk names that human as the one partner.</summary>
    /// <remarks>
    /// <para>Purpose: The contrast with the case above: the reference's wording for one human.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: One addressable seat and a partner with its code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithOneHumanAndAiMessagesOffTheTalkNamesThePartner()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai), new DiplomacySettings { AiMessages = false });

        TalkPromptRead read = TalkPromptReader.Read(map, state, new SeatId(2));

        Assert.Equal([1], read.Addressable.Select(seat => seat.Number));
        Assert.Equal([state.Seats[0].Code.ToString()], read.Input.MessagePartners.Select(partner => partner.Code));
    }

    /// <summary>A human who is out is never spoken to, and the others still are.</summary>
    /// <remarks>
    /// <para>Purpose: Three humans, one knocked out: an AI's message to the fallen one is dropped.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The fallen human is not addressable, and only the other two messages are stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHumanWhoIsOutIsNeverSpokenTo()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.KnockOut(DiplomacyMatches.Match(SeatKind.Human, SeatKind.Human, SeatKind.Human, SeatKind.Ai), new SeatId(2));

        TalkPromptRead read = TalkPromptReader.Read(map, state, new SeatId(4));
        TalkStored stored = TalkResults.Store(map, state, 1, ImmutableSortedDictionary<int, TalkResult>.Empty.Add(4, Says((1, "To one."), (2, "To the fallen."), (3, "To three."))), new ListedSources([]));

        Assert.Equal([1, 3], read.Addressable.Select(seat => seat.Number));
        Assert.Equal(["To one.", "To three."], stored.Sent[4].Select(message => message.Text));
    }

    /// <summary>Two AI seats write to the same human, and the human reads both in order and nothing between the AIs.</summary>
    /// <remarks>
    /// <para>Purpose: What each human may read after a round, for a lineup with two humans and two AI seats.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The first human reads the lines of both AI seats in the order of their seats. The second human reads only the line meant for it. Neither reads the line between the AI seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachHumanReadsOnlyTheLinesOfItsOwnAfterARound()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        ImmutableSortedDictionary<int, TalkResult> results = ImmutableSortedDictionary<int, TalkResult>.Empty
            .Add(4, Says((1, "Four to one."), (3, "Four to three.")))
            .Add(3, Says((1, "Three to one."), (2, "Three to two."), (4, "Three to four.")));

        MatchState after = TalkResults.Store(map, state, 1, results, new ListedSources([])).State;

        Assert.Equal(["Three to one.", "Three to two.", "Three to four.", "Four to one.", "Four to three."], after.Diplomacy.Messages.Select(message => message.Text));
        Assert.Equal(["Three to one.", "Three to four.", "Four to one.", "Four to three."], MessageVisibility.VisibleTo(after, MessageReader.Player, new SeatId(1)).Select(message => message.Text));
        Assert.Equal(["Three to two.", "Three to four.", "Four to three."], MessageVisibility.VisibleTo(after, MessageReader.Player, new SeatId(2)).Select(message => message.Text));
    }

    /// <summary>An AI at a table of six speaks to each of the five other sides.</summary>
    /// <remarks>
    /// <para>Purpose: The widest table a match takes: three humans and three AI seats, so five other sides.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Five addressable seats, and five messages stored in the order written, numbered one after another.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAiAtATableOfSixSpeaksToEachOfFiveOtherSides()
    {
        GameMap map = StoredStates.Map("global");
        MatchState state = StoredStates.Start("global", StoredStates.Settings(false), 7, [.. new[] { SeatKind.Human, SeatKind.Human, SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai }.Select(kind => new SeatRequest(kind))]);

        TalkPromptRead read = TalkPromptReader.Read(map, state, new SeatId(4));
        TalkStored stored = TalkResults.Store(map, state, 1, ImmutableSortedDictionary<int, TalkResult>.Empty.Add(4, Says((6, "Six."), (5, "Five."), (3, "Three."), (2, "Two."), (1, "One."))), new ListedSources([]));

        Assert.Equal([1, 2, 3, 5, 6], read.Addressable.Select(seat => seat.Number));
        Assert.Equal(["Six.", "Five.", "Three.", "Two.", "One."], stored.Sent[4].Select(message => message.Text));
        Assert.Equal([1, 2, 3, 4, 5], stored.Sent[4].Select(message => message.Id));
    }
}
