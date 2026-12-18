using AgentWars.Core.Seats;
using AgentWars.Presentation.Messages;
using AgentWars.Presentation.Reports;

namespace AgentWars.Presentation.Tests.Reports;

/// <summary>Tests the Message entries of the Reports log.</summary>
/// <remarks>
/// <para>Purpose: Checks that a commander's words make one entry for each turn, that later words update it, that a restart repeats nothing, and that the filter and the unread count follow the sender.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SpeechReportTests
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

    /// <summary>The names of the sides in the cases.</summary>
    /// <remarks>
    /// <para>Purpose: One human and two AI sides, which the side codes name h1, a1 and a2.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly IReadOnlyDictionary<string, string> Codes = SideCodeText.Names([(new SideCode(SeatKind.Human, 1), "Aurora"), (new SideCode(SeatKind.Ai, 1), "Borea"), (new SideCode(SeatKind.Ai, 2), "Cinder")]);

    /// <summary>Names a side.</summary>
    /// <remarks>
    /// <para>Purpose: The names that the codes stand for.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: Aurora, Borea or Cinder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The side.</param>
    private static string NameOf(SeatId seat) => seat.Number switch { 1 => "Aurora", 2 => "Borea", _ => "Cinder" };

    /// <summary>Makes the report of a dispatch.</summary>
    /// <remarks>
    /// <para>Purpose: Words of one commander for a case.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: A report as the viewer 1 sees it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The commander's side.</param>
    /// <param name="strategy">The strategy note.</param>
    /// <param name="broadcast">The broadcast.</param>
    private static SpeechReport Said(int seat, string? strategy, string? broadcast = null) => SpeechReport.Build(new CommanderDispatch(Seat(seat), 4, broadcast, strategy, [new SpokenLine(Seat(3), "to three"), new SpokenLine(Seat(1), "to you")]), NameOf, Codes, Seat(1));

    /// <summary>Two commanders in one turn and one of them in the next.</summary>
    /// <remarks>
    /// <para>Purpose: A commander's words of a turn make one Reports entry.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Three entries, newest first, each tagged with its turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OneEntryForEachSideAndTurn()
    {
        ReportLog log = ReportLog.Empty
            .FileSpeech("T4", Said(2, "a"), 4, null)
            .FileSpeech("T4", Said(3, "b"), 4, null)
            .FileSpeech("T5", Said(2, "c"), 5, null);

        Assert.Equal(3, log.Entries.Length);
        Assert.All(log.Entries, entry => Assert.Equal(ReportKind.Message, entry.Kind));
        Assert.Equal([2, 3, 2], log.Entries.Select(entry => entry.Sender!.Value.Number));
        Assert.Equal(["T5", "T4", "T4"], log.Entries.Select(entry => entry.Tag));
    }

    /// <summary>A second note from the same commander and turn.</summary>
    /// <remarks>
    /// <para>Purpose: The entry is updated and not added again, and an unread entry counts once.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One entry with the new note, at the top, counted once as unread.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LaterWordsOfTheSameTurnUpdateTheEntry()
    {
        ReportLog log = ReportLog.Empty.FileSpeech("T4", Said(2, "first"), 4, null).FileSpeech("T4", Said(3, "other"), 4, null).FileSpeech("T4", Said(2, "second"), 4, null);

        Assert.Equal(2, log.Entries.Length);
        Assert.Equal("second", log.Entries[0].Speech!.Strategy);
        Assert.Equal(2, log.Unread);
    }

    /// <summary>A feed restarts and sends words that the log already has.</summary>
    /// <remarks>
    /// <para>Purpose: A restart must not repeat entries, and must not mark a read entry as unread.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The log is the same value, and the entry stays read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSameWordsAgainChangeNothing()
    {
        ReportLog log = ReportLog.Empty.FileSpeech("T4", Said(2, "plan"), 4, "Model").Open().Leave();
        Assert.Equal(0, log.Unread);

        ReportLog again = log.FileSpeech("T4", Said(2, "plan"), 4, "Model");

        Assert.Same(log, again);
        Assert.Equal(0, again.Unread);
    }

    /// <summary>The same words, filed again under another model.</summary>
    /// <remarks>
    /// <para>Purpose: The label at the right belongs to the entry.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The entry has the new label and is not duplicated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADifferentModelLabelUpdatesTheEntry()
    {
        ReportLog log = ReportLog.Empty.FileSpeech("T4", Said(2, "plan"), 4, "Old").FileSpeech("T4", Said(2, "plan"), 4, "New");

        Assert.Equal("New", Assert.Single(log.Entries).Model);
    }

    /// <summary>Filter on the second AI side.</summary>
    /// <remarks>
    /// <para>Purpose: Show reports from a commander lists only its Message entries.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only the entries of that sender are visible.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSenderFilterFindsEntriesBySender()
    {
        ReportLog log = ReportLog.Empty.FileSpeech("T4", Said(2, "a"), 4, null).FileSpeech("T4", Said(3, "b"), 4, null).FileSpeech("T5", Said(2, "c"), 5, null).Filtered(Seat(2));

        Assert.Equal([2, 2], log.Visible().Select(entry => entry.Sender!.Value.Number));
        Assert.Equal(3, log.Entries.Length);
    }

    /// <summary>The Reports tab is closed and an entry that was read gets new words.</summary>
    /// <remarks>
    /// <para>Purpose: The unread count counts an updated entry once.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One unread.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUpdatedReadEntryIsUnreadOnce()
    {
        ReportLog log = ReportLog.Empty.FileSpeech("T4", Said(2, "a"), 4, null).FileSpeech("T4", Said(3, "b"), 4, null).Open().Leave();

        log = log.FileSpeech("T4", Said(2, "a, more"), 4, null);

        Assert.Equal(1, log.Unread);
        Assert.Equal(2, log.Entries.Length);
    }

    /// <summary>A commander with a broadcast, two lines and a note.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's messageReportBody order: sender, broadcast, `To {name}` lines in side order, Strategy.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The plain text reads in that order, and the viewer is You.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheReportHoldsTheSenderTheBroadcastTheLinesAndTheNote()
    {
        SpeechReport report = Said(2, "Hold", "Peace");

        Assert.Equal("Borea\n\U0001F4E3 Peace\nTo You: to you\nTo Cinder: to three\nStrategy: Hold", report.AsText());
        Assert.True(report.Lines[0].IsYou);
        Assert.False(report.Lines[1].IsYou);
    }

    /// <summary>A note and a line with codes.</summary>
    /// <remarks>
    /// <para>Purpose: Side codes show as names, and a changed text keeps the original for the tooltip.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The names are in, the originals are kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SideCodesInTheTextsBecomeNamesAndKeepTheirOriginal()
    {
        var dispatch = new CommanderDispatch(Seat(2), 4, "a2 rises", "Watch a2 and h1", [new SpokenLine(Seat(3), "a1 is quiet")]);

        SpeechReport report = SpeechReport.Build(dispatch, NameOf, Codes, Seat(1));

        Assert.Equal("Cinder rises", report.Broadcast);
        Assert.Equal("a2 rises", report.BroadcastOriginal);
        Assert.Equal("Watch Cinder and Aurora", report.Strategy);
        Assert.Equal("Watch a2 and h1", report.StrategyOriginal);
        Assert.Equal(("Borea is quiet", "a1 is quiet"), (report.Lines[0].Text, report.Lines[0].Original));
    }

    /// <summary>A strategy note of 30,000 characters.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing is cut: the entry wraps it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The whole note is in the report and the entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALongNoteIsKeptWhole()
    {
        string note = new('y', 30_000);

        ReportLog log = ReportLog.Empty.FileSpeech("T4", Said(2, note), 4, null);

        Assert.Equal(note, log.Entries[0].Speech!.Strategy);
        Assert.Contains(note, log.Entries[0].Body.Sections[0].Lines[0].Text, StringComparison.Ordinal);
    }

    /// <summary>A line with BBCode.</summary>
    /// <remarks>
    /// <para>Purpose: The entry draws text, so it must reach it as typed.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The text is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TextThatLooksLikeMarkupIsKept()
    {
        SpeechReport report = Said(2, "[b]x[/b] <i>y</i>");

        Assert.Equal("[b]x[/b] <i>y</i>", report.Strategy);
    }

    /// <summary>Two hundred and ten commanders' turns.</summary>
    /// <remarks>
    /// <para>Purpose: The list keeps 200 entries and drops the oldest.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 200 entries, the newest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheListKeepsItsTwoHundredEntries()
    {
        ReportLog log = ReportLog.Empty;
        for (int turn = 1; turn <= 210; turn++)
        {
            log = log.FileSpeech("T" + turn, Said(2, "n" + turn), turn, null);
        }

        Assert.Equal(ReportLog.MaxEntries, log.Entries.Length);
        Assert.Equal(210, log.Entries[0].Turn);
        Assert.Equal(11, log.Entries[^1].Turn);
    }

    /// <summary>A commander with only a note.</summary>
    /// <remarks>
    /// <para>Purpose: No empty line is drawn.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The report has the sender and the note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASideWithNoLinesStillMakesAnEntryForItsNote()
    {
        SpeechReport report = SpeechReport.Build(new CommanderDispatch(Seat(2), 4, null, "Hold", []), NameOf, Codes, null);

        Assert.Equal("Borea\nStrategy: Hold", report.AsText());
    }

    /// <summary>A turn and two beats of one commander give three entries, and a line of the same beat replaces its own entry only.</summary>
    [Fact]
    public void ATurnAndTwoBeatsGiveThreeEntriesAndACommandersLineReplacesItsOwn()
    {
        ReportLog log = ReportLog.Empty
            .FileSpeech("T4", Said(2, "plan"), 4, null)
            .FileSpeech("B1", Said(2, "one"), 4, null, "tb#1")
            .FileSpeech("B2", Said(2, "two"), 4, null, "tb#2")
            .FileSpeech("B2", Said(2, "two again"), 4, null, "tb#2");

        Assert.Equal(["B2", "B1", "T4"], log.Entries.Select(entry => entry.Tag));
        Assert.Equal(ReportLog.BeatTag(2), log.Entries[0].Tag);
        Assert.Contains("two again", log.Entries[0].Speech!.AsText(), StringComparison.Ordinal);
    }

    /// <summary>Two battles of one turn that both reach beat 2 keep an entry each, and an unknown battle has its own entry.</summary>
    [Fact]
    public void TwoBattlesOfOneTurnKeepAnEntryEachAndAnUnknownBattleHasItsOwn()
    {
        ReportLog log = ReportLog.Empty
            .FileSpeech("B2", Said(2, "first"), 4, null, "a#2")
            .FileSpeech("B2", Said(2, "second"), 4, null, "b#2")
            .FileSpeech("T4", Said(2, "unknown"), 4, null, "?")
            .FileSpeech("T4", Said(2, "turn"), 4, null);

        Assert.Equal(4, log.Entries.Length);
    }
}
