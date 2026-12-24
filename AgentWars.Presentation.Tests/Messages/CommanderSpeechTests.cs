using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Messages;

namespace AgentWars.Presentation.Tests.Messages;

/// <summary>Tests the client's store of what the commanders said.</summary>
/// <remarks>
/// <para>Purpose: Checks that broadcasts, strategy notes and lines are put together for each commander and turn, that later words replace earlier ones, and that a restart gives no news.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommanderSpeechTests
{
    /// <summary>Makes a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Short names for the sides in the cases below.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The side with that number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The number.</param>
    private static SeatId Seat(int number) => new(number);

    /// <summary>A broadcast, a note and two lines of one commander.</summary>
    /// <remarks>
    /// <para>Purpose: The host sends them in two feeds, and the window wants them whole.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One dispatch with the broadcast, the note and the lines in side order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WordsAndLinesMakeOneDispatch()
    {
        SpeechTaken words = CommanderSpeech.Empty.TakeWords(false, [new SpokenWords(Seat(2), 4, " Hear us ", "Hold the line")]);
        SpeechTaken lines = words.Speech.TakeMessages(false, [new SpokenMessage(Seat(2), Seat(4), 4, "to four"), new SpokenMessage(Seat(2), Seat(3), 4, "to three")]);

        CommanderDispatch dispatch = lines.Speech.Dispatch(Seat(2), 4);

        Assert.Equal("Hear us", dispatch.Broadcast);
        Assert.Equal("Hold the line", dispatch.Strategy);
        Assert.Equal(["to four", "to three"], dispatch.Lines.Select(line => line.Text));
        Assert.Equal(2, Assert.Single(lines.Changed).Lines.Length);
        Assert.Equal(2, Assert.Single(lines.Speech.All()).Lines.Length);
    }

    /// <summary>A second note for the same commander and turn.</summary>
    /// <remarks>
    /// <para>Purpose: A commander that is consulted again replaces its note.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One dispatch, with the later note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LaterWordsReplaceEarlierOnesOfTheSameTurn()
    {
        CommanderSpeech speech = CommanderSpeech.Empty.TakeWords(false, [new SpokenWords(Seat(2), 4, null, "first")]).Speech
            .TakeWords(false, [new SpokenWords(Seat(2), 4, null, "second")]).Speech;

        Assert.Equal("second", speech.Dispatch(Seat(2), 4).Strategy);
        Assert.Single(speech.All());
    }

    /// <summary>The host sends the whole feed again.</summary>
    /// <remarks>
    /// <para>Purpose: A client that reconnects must not open the window for old words, or repeat anything.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The store holds only the new feed and the news is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARestartReplacesTheStoreAndGivesNoNews()
    {
        CommanderSpeech speech = CommanderSpeech.Empty.TakeWords(false, [new SpokenWords(Seat(2), 4, null, "old")]).Speech;

        SpeechTaken again = speech.TakeWords(true, [new SpokenWords(Seat(3), 4, null, "new")]);

        Assert.Empty(again.Changed);
        Assert.Equal(["new"], again.Speech.All().Select(dispatch => dispatch.Strategy));
        Assert.False(again.Speech.Dispatch(Seat(2), 4).HasProse);
    }

    /// <summary>A commander that said nothing in a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Its tab stays off.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The dispatch has no prose and is not listed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASideWithNoWordHasNoProse()
    {
        CommanderSpeech speech = CommanderSpeech.Empty.TakeWords(false, [new SpokenWords(Seat(2), 4, "  ", null)]).Speech;

        Assert.False(speech.Dispatch(Seat(3), 4).HasProse);
        Assert.False(speech.Dispatch(Seat(2), 4).HasProse);
        Assert.Empty(speech.All());
    }

    /// <summary>Words that hold BBCode, HTML and a placeholder.</summary>
    /// <remarks>
    /// <para>Purpose: The texts of commanders are untrusted, and the store must never read or change them.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The text comes out unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TextThatLooksLikeMarkupIsKeptAsItIs()
    {
        const string Text = "[b]bold[/b] <script>alert(1)</script> {0} %s [url=x]y[/url]";
        CommanderSpeech speech = CommanderSpeech.Empty.TakeMessages(false, [new SpokenMessage(Seat(2), Seat(3), 1, Text)]).Speech;

        Assert.Equal(Text, speech.Dispatch(Seat(2), 1).Lines[0].Text);
    }

    /// <summary>A strategy note of 20,000 characters.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing is cut: a long note wraps in the window.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The whole note is there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AVeryLongWordIsKeptWhole()
    {
        string note = new('x', 20_000);
        CommanderSpeech speech = CommanderSpeech.Empty.TakeWords(false, [new SpokenWords(Seat(2), 4, null, note)]).Speech;

        Assert.Equal(note, speech.Dispatch(Seat(2), 4).Strategy);
        Assert.Equal(note, MessageSections.Of(speech.Dispatch(Seat(2), 4))[0].Body);
    }

    /// <summary>Two lines of one commander and a note of another in one part.</summary>
    /// <remarks>
    /// <para>Purpose: The window needs each dispatch once, oldest turn first and in side order.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two dispatches in that order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNewsListsEachTouchedCommanderOnce()
    {
        SpeechTaken taken = CommanderSpeech.Empty.TakeMessages(false, [new SpokenMessage(Seat(3), Seat(2), 5, "a"), new SpokenMessage(Seat(3), Seat(4), 5, "b"), new SpokenMessage(Seat(2), Seat(3), 4, "c")]);

        Assert.Equal([(4, 2), (5, 3)], taken.Changed.Select(dispatch => (dispatch.Turn, dispatch.Seat.Number)));
        Assert.Equal(2, taken.Changed[1].Lines.Length);
    }

    /// <summary>A battle's lines are kept apart by battle and beat, and the turn's dispatch has none of them.</summary>
    [Fact]
    public void ABattlesLinesAreKeptApartByBattleAndBeat()
    {
        CommanderSpeech speech = CommanderSpeech.Empty
            .TakeWords(false, [new SpokenWords(Seat(2), 4, "hear", null)]).Speech
            .TakeMessages(false,
            [
                new SpokenMessage(Seat(2), Seat(3), 4, "turn line"),
                new SpokenMessage(Seat(2), Seat(3), 4, "beat one") { InBattle = true, BattleId = "a", Beat = 1 },
                new SpokenMessage(Seat(2), Seat(3), 4, "beat two") { InBattle = true, BattleId = "a", Beat = 2 },
                new SpokenMessage(Seat(2), Seat(3), 4, "beat two of b") { InBattle = true, BattleId = "b", Beat = 2 },
                new SpokenMessage(Seat(2), Seat(3), 4, "unknown") { InBattle = true },
            ]).Speech;

        ImmutableArray<CommanderDispatch> all = speech.All();

        Assert.Equal(5, all.Length);
        Assert.Equal("turn line", Assert.Single(speech.Dispatch(Seat(2), 4).Lines).Text);
        Assert.False(speech.Dispatch(Seat(2), 4).InBattle);
        Assert.Single(all, dispatch => dispatch.BattlePart == "a#2");
        Assert.Single(all, dispatch => dispatch.BattlePart == "b#2" && dispatch.Beat == 2);
        Assert.Single(all, dispatch => dispatch.BattlePart == "?" && dispatch.Beat is null);
    }

    /// <summary>A beat's broadcast and strategy file with that beat, and the turn's dispatch keeps its own.</summary>
    [Fact]
    public void ABeatsWordsFileWithThatBeat()
    {
        SpeechTaken taken = CommanderSpeech.Empty.TakeWords(false,
        [
            new SpokenWords(Seat(2), 4, "turn words", null),
            new SpokenWords(Seat(2), 4, "beat words", "beat plan") { Battle = "a", Beat = 3 },
        ]);

        CommanderDispatch beat = Assert.Single(taken.Changed, dispatch => dispatch.InBattle);
        Assert.Equal("a#3", beat.BattlePart);
        Assert.Equal(("a", 3), (beat.BattleId, beat.Beat));
        Assert.Equal(("beat words", "beat plan"), (beat.Broadcast, beat.Strategy));
        Assert.Equal("turn words", taken.Speech.Dispatch(Seat(2), 4).Broadcast);
        Assert.Null(taken.Speech.Dispatch(Seat(2), 4).Strategy);
    }

    /// <summary>The turn's words come first, then each battle's beats by number.</summary>
    [Fact]
    public void BeatsFollowTheTurnInNumberOrder()
    {
        CommanderSpeech speech = CommanderSpeech.Empty.TakeWords(false,
        [
            new SpokenWords(Seat(2), 4, "beat ten", null) { Battle = "a", Beat = 10 },
            new SpokenWords(Seat(2), 4, "beat two", null) { Battle = "a", Beat = 2 },
            new SpokenWords(Seat(2), 4, "turn", null),
        ]).Speech;

        Assert.Equal(["turn", "beat two", "beat ten"], speech.All().Select(dispatch => dispatch.Broadcast));
    }

    /// <summary>A match without battles files exactly what it filed before.</summary>
    [Fact]
    public void AMatchWithoutBattlesFilesWhatItFiledBefore()
    {
        CommanderSpeech speech = CommanderSpeech.Empty.TakeMessages(false, [new SpokenMessage(Seat(2), Seat(3), 4, "a"), new SpokenMessage(Seat(2), Seat(3), 4, "b")]).Speech;

        CommanderDispatch only = Assert.Single(speech.All());

        Assert.Null(only.BattlePart);
        Assert.Equal(2, only.Lines.Length);
    }
}
