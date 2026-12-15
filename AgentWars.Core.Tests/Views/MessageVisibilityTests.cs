using AgentWars.Core.Diplomacy;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Diplomacy;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Views;

/// <summary>Tests who may read which message.</summary>
/// <remarks>
/// <para>Purpose: Proves every cell of the visibility table, for matches with one, two and three humans.</para>
/// <para>When to use: Run with the Views tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MessageVisibilityTests
{
    /// <summary>Makes a match and stores one message of each kind that a table cell tells apart.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the cases the same set of messages: Public from the first human, a direct message from the first human to the second seat, one from the first human to the third seat, one from the third seat back to the first human, and one between the two last seats.</para>
    /// <para>When to use: At the start of a case.</para>
    /// <para>Expected outcome: A state whose messages are numbered 1 to 5 in the order above.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reveal">Whether the match reveals direct messages after it ends.</param>
    /// <param name="kinds">The kinds of the four seats.</param>
    private static MatchState Match(bool reveal, params SeatKind[] kinds)
    {
        MatchState state = DiplomacyMatches.With(DiplomacyMatches.Match(kinds), new DiplomacySettings { RevealDirectMessages = reveal });
        MatchDiplomacy diplomacy = state.Diplomacy;
        diplomacy = MessageRules.AddSent(diplomacy, new SeatId(1), null, "public", 1).Diplomacy;
        diplomacy = MessageRules.AddSent(diplomacy, new SeatId(1), new SeatId(2), "one-to-two", 1).Diplomacy;
        diplomacy = MessageRules.AddSent(diplomacy, new SeatId(1), new SeatId(3), "one-to-three", 1).Diplomacy;
        diplomacy = MessageRules.AddSent(diplomacy, new SeatId(3), new SeatId(1), "three-to-one", 1).Diplomacy;
        diplomacy = MessageRules.AddSent(diplomacy, new SeatId(3), new SeatId(4), "three-to-four", 1).Diplomacy;
        return state with { Diplomacy = diplomacy };
    }

    /// <summary>Reads the texts that a reader may read.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: In the cases below.</para>
    /// <para>Expected outcome: The texts in the order they were sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="reader">The row.</param>
    /// <param name="own">The seat the reader holds, or null.</param>
    private static string[] Read(MatchState state, MessageReader reader, int? own) =>
        [.. MessageVisibility.VisibleTo(state, reader, own is { } number ? new SeatId(number) : null).Select(message => message.Text)];

    /// <summary>A human seat reads Public, what it wrote or was sent, and every line between two AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: The first row of the table, with two humans and two AI seats.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Each human reads its own lines, Public and the line between the two AI seats. A direct message between two other humans and a line between another human and an AI stay hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHumanSeatReadsPublicAndItsOwnLines()
    {
        MatchState state = Match(false, SeatKind.Human, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);

        Assert.Equal(["public", "one-to-two", "one-to-three", "three-to-one", "three-to-four"], Read(state, MessageReader.Player, 1));
        Assert.Equal(["public", "one-to-two", "three-to-four"], Read(state, MessageReader.Player, 2));
        Assert.Equal(["public", "three-to-four"], Read(state, MessageReader.Player, 4));
    }

    /// <summary>A watcher reads every message of an AI and Public, and its own seat's lines.</summary>
    /// <remarks>
    /// <para>Purpose: The second row of the table.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A watcher with no seat reads Public and every message that an AI wrote or was sent, but not the direct message between two humans. With a seat it also reads that seat's own lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWatcherReadsEveryMessageOfAnAiAndItsOwnLines()
    {
        MatchState state = Match(true, SeatKind.Human, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);

        Assert.Equal(["public", "one-to-three", "three-to-one", "three-to-four"], Read(state, MessageReader.Watcher, null));
        Assert.Equal(["public", "one-to-two", "one-to-three", "three-to-one", "three-to-four"], Read(state, MessageReader.Watcher, 2));
        Assert.Equal(["public", "one-to-three", "three-to-one", "three-to-four"], Read(state, MessageReader.Watcher, 4).Where(text => text != "one-to-two"));
    }

    /// <summary>Everyone reads the direct messages between two humans after the match only when the match reveals them.</summary>
    /// <remarks>
    /// <para>Purpose: The third row of the table.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: With the option off the row reads what the watcher reads. With it on it reads everything.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryoneAfterTheMatchReadsDirectMessagesOnlyWhenTheyAreRevealed()
    {
        MatchState hidden = Match(false, SeatKind.Human, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchState revealed = Match(true, SeatKind.Human, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);

        Assert.Equal(["public", "one-to-three", "three-to-one", "three-to-four"], Read(hidden, MessageReader.Everyone, null));
        Assert.Equal(["public", "one-to-two", "one-to-three", "three-to-one", "three-to-four"], Read(hidden, MessageReader.Everyone, 1));
        Assert.Equal(["public", "one-to-two", "one-to-three", "three-to-one", "three-to-four"], Read(revealed, MessageReader.Everyone, null));
    }

    /// <summary>With three humans a direct message between two of them stays hidden from the third.</summary>
    /// <remarks>
    /// <para>Purpose: The cell "between two other humans" for a player and a watcher, with three humans.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The third human does not read the message between the first two, and a watcher does not either.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADirectMessageBetweenTwoHumansIsHiddenFromTheThird()
    {
        MatchState state = Match(true, SeatKind.Human, SeatKind.Human, SeatKind.Human, SeatKind.Ai);

        Assert.DoesNotContain("one-to-two", Read(state, MessageReader.Player, 3));
        Assert.DoesNotContain("one-to-two", Read(state, MessageReader.Watcher, 3));
        Assert.DoesNotContain("one-to-two", Read(state, MessageReader.Watcher, null));
        Assert.Contains("one-to-two", Read(state, MessageReader.Everyone, 3));
    }

    /// <summary>With one human, only that human's own lines and Public are read, and a knocked-out human keeps the row.</summary>
    /// <remarks>
    /// <para>Purpose: The cells for a match with one human, and the rule that a knocked-out player keeps the first row.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A single human reads Public and what it wrote or was sent. The row for a client depends on the match phase and on watching, not on whether the seat is out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARowComesFromTheMatchAndNotFromTheSeat()
    {
        MatchState state = Match(false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);
        MatchState fallen = DiplomacyMatches.KnockOut(state, new SeatId(1));
        MatchState ended = state with { Phase = MatchPhase.Ended };

        Assert.Equal(["public", "one-to-two", "one-to-three", "three-to-one", "three-to-four"], Read(state, MessageReader.Player, 1));
        Assert.Equal(MessageReader.Player, MessageVisibility.ReaderFor(fallen, false));
        Assert.Equal(MessageReader.Watcher, MessageVisibility.ReaderFor(fallen, true));
        Assert.Equal(MessageReader.Everyone, MessageVisibility.ReaderFor(ended, false));
        Assert.Equal(MessageReader.Everyone, MessageVisibility.ReaderFor(ended, true));
        Assert.Equal(["public", "one-to-two", "one-to-three", "three-to-one", "three-to-four"], Read(fallen, MessageReader.Player, 1));
    }

    /// <summary>Every cell of the table: four kinds of reader and five kinds of line, with one human and with two.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the whole table, so a change to one cell is seen.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Each reader reads exactly the lines that the table names. A player who is out reads as a player, and a direct message between two humans is read only after the match and only when it is revealed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="humans">How many human seats the match has, seats 1 and up.</param>
    /// <param name="readerName">The reader: player, fallen, watcher or ended.</param>
    /// <param name="own">The seat the reader holds, or 0 for none.</param>
    /// <param name="expected">The texts it reads, joined by a comma.</param>
    [Theory]
    [InlineData(1, "player", 1, "public,one-to-two,one-to-three,three-to-one,three-to-four")]
    [InlineData(1, "fallen", 1, "public,one-to-two,one-to-three,three-to-one,three-to-four")]
    [InlineData(1, "watcher", 0, "public,one-to-two,one-to-three,three-to-one,three-to-four")]
    [InlineData(1, "ended", 0, "public,one-to-two,one-to-three,three-to-one,three-to-four")]
    [InlineData(2, "player", 1, "public,one-to-two,one-to-three,three-to-one,three-to-four")]
    [InlineData(2, "player", 2, "public,one-to-two,three-to-four")]
    [InlineData(2, "fallen", 2, "public,one-to-two,three-to-four")]
    [InlineData(2, "watcher", 0, "public,one-to-three,three-to-one,three-to-four")]
    [InlineData(2, "ended", 0, "public,one-to-three,three-to-one,three-to-four")]
    public void TheWholeTableHoldsForOneHumanAndForTwo(int humans, string readerName, int own, string expected)
    {
        SeatKind[] kinds = [.. Enumerable.Range(1, 4).Select(seat => seat <= humans ? SeatKind.Human : SeatKind.Ai)];
        MatchState state = Match(false, kinds);
        if (readerName == "fallen")
        {
            state = DiplomacyMatches.KnockOut(state, new SeatId(own));
        }

        MessageReader reader = readerName switch { "watcher" => MessageReader.Watcher, "ended" => MessageReader.Everyone, _ => MessageReader.Player };

        Assert.Equal(expected.Split(','), Read(state, reader, own == 0 ? null : own));
    }

    /// <summary>With two humans, a line between one human and an AI side is hidden from the other human while the match runs.</summary>
    /// <remarks>
    /// <para>Purpose: The privacy of a human's talk with an AI side, which is not part of what every human reads.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Human 2 does not read the line from human 1 to AI 3 and back, also when human 2 is out. A watcher reads it, and everyone reads it once the match has ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALineBetweenOneHumanAndAnAiSideIsHiddenFromTheOtherHumanUntilTheMatchEnds()
    {
        MatchState state = Match(false, SeatKind.Human, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchState fallen = DiplomacyMatches.KnockOut(state, new SeatId(2));

        Assert.DoesNotContain("one-to-three", Read(state, MessageReader.Player, 2));
        Assert.DoesNotContain("three-to-one", Read(state, MessageReader.Player, 2));
        Assert.DoesNotContain("one-to-three", Read(fallen, MessageReader.Player, 2));
        Assert.Contains("one-to-three", Read(state, MessageReader.Watcher, null));
        Assert.Contains("one-to-three", Read(state with { Phase = MatchPhase.Ended }, MessageReader.Everyone, 2));
    }
}
