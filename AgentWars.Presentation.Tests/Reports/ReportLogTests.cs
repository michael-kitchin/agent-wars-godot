using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Reports;

namespace AgentWars.Presentation.Tests.Reports;

/// <summary>Checks the report log of a match.</summary>
/// <remarks>
/// <para>Purpose: The log ports the reference report list and its unread and fresh marks.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The limit, order, count, filter and tags read as the reference reads them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReportLogTests
{
    /// <summary>Files a notice.</summary>
    /// <remarks>
    /// <para>Purpose: Most tests need entries.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The log with a notice added.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="log">The log.</param>
    /// <param name="text">The text.</param>
    private static ReportLog Notice(ReportLog log, string text) => log.File(ReportKind.Notice, "T1", ReportText.Plain(text));

    /// <summary>Entries come newest first and the log keeps 200.</summary>
    /// <remarks>
    /// <para>Purpose: The reference prepends each entry and drops the oldest past 200.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The newest is first, the oldest 5 are gone, and the numbers keep growing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EntriesComeNewestFirstAndTheLogKeepsTwoHundred()
    {
        ReportLog log = ReportLog.Empty;
        for (int index = 1; index <= 205; index++)
        {
         log = Notice(log, "n" + index);
        }

        Assert.Equal(200, log.Entries.Length);
        Assert.Equal("n205", log.Entries[0].Body.Sections[0].Lines[0].Text);
        Assert.Equal("n6", log.Entries[^1].Body.Sections[0].Lines[0].Text);
        Assert.Equal(205, log.Entries[0].Number);
    }

    /// <summary>Tags read T and the turn, and the kinds have the reference labels.</summary>
    /// <remarks>
    /// <para>Purpose: A turn tag is T7, and no turn gives no tag.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The labels are Turn report, Message and Notice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TagsAndKindLabelsAreTheReferences()
    {
        Assert.Equal("T7", ReportLog.Tag(7));
        Assert.Equal(string.Empty, ReportLog.Tag(null));
        ReportLog log = ReportLog.Empty.File(ReportKind.Turn, "T1", ReportText.Plain("a")).File(ReportKind.Message, "T1", ReportText.Plain("b")).File(ReportKind.Notice, "T1", ReportText.Plain("c"));
        Assert.Equal(["Notice", "Message", "Turn report"], log.Entries.Select(entry => entry.Label));
    }

    /// <summary>The unread count counts what was filed while the tab was closed, and opening clears it.</summary>
    /// <remarks>
    /// <para>Purpose: The rail shows the count and hides it at zero.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two unread, none after opening, and none while the tab stays open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnreadCountsReportsFiledWhileTheTabIsClosed()
    {
        ReportLog log = Notice(Notice(ReportLog.Empty, "a"), "b");
        Assert.Equal(2, log.Unread);
        log = log.Open();
        Assert.Equal(0, log.Unread);
        log = Notice(log, "c");
        Assert.Equal(0, log.Unread);
        log = Notice(log.Leave(), "d");
        Assert.Equal(1, log.Unread);
    }

    /// <summary>Entries filed since the tab was last left are fresh, and leaving clears the dots.</summary>
    /// <remarks>
    /// <para>Purpose: The reference marks them with a gold dot until the next leave.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: New entries are fresh, old ones are not after a leave.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FreshEntriesAreThoseFiledSinceTheTabWasLeft()
    {
        ReportLog log = Notice(ReportLog.Empty, "a").Open();
        Assert.All(log.Entries, entry => Assert.True(log.IsFresh(entry)));
        log = Notice(log.Leave(), "b");
        Assert.True(log.IsFresh(log.Entries[0]));
        Assert.False(log.IsFresh(log.Entries[1]));
        log = log.Open().Leave();
        Assert.All(log.Entries, entry => Assert.False(log.IsFresh(entry)));
    }

    /// <summary>The filter hides only the messages of other sides.</summary>
    /// <remarks>
    /// <para>Purpose: Turn reports and notices stay for any choice.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Everyone shows all, and one seat shows its messages, the reports and the notices.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFilterHidesOnlyMessagesOfOtherSides()
    {
        SeatId one = new(1);
        SeatId two = new(2);
        ReportLog log = ReportLog.Empty
         .File(ReportKind.Message, "T1", ReportText.Plain("one"), one)
         .File(ReportKind.Message, "T1", ReportText.Plain("two"), two)
         .File(ReportKind.Turn, "T1", ReportText.Plain("turn"))
         .File(ReportKind.Notice, "T1", ReportText.Plain("notice"));
        Assert.Equal(4, log.Visible().Count());
        string[] shown = [.. log.Filtered(two).Visible().Select(entry => entry.Body.Sections[0].Lines[0].Text)];
        Assert.Equal(["notice", "turn", "two"], shown);
        Assert.Equal(4, log.Filtered(two).Filtered(null).Visible().Count());
    }

    /// <summary>The unread count never passes the entries held.</summary>
    /// <remarks>
    /// <para>Purpose: The reference caps it by the list length.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: At most 200.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnreadNeverExceedsWhatTheLogHolds()
    {
        ReportLog log = ReportLog.Empty;
        for (int index = 0; index < 250; index++)
        {
         log = Notice(log, "n");
        }

        Assert.Equal(200, log.Unread);
    }

    /// <summary>Reports joins Orders as an enabled console tab.</summary>
    /// <remarks>
    /// <para>Purpose: The other tabs wait for later work.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Orders and Reports are enabled and Commanders is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyOrdersAndReportsAreEnabledOnTheRail()
    {
        Assert.True(AgentWars.Presentation.Panels.ConsoleState.IsEnabled(AgentWars.Presentation.Panels.ConsoleTab.Reports));
        Assert.False(AgentWars.Presentation.Panels.ConsoleState.IsEnabled(AgentWars.Presentation.Panels.ConsoleTab.Command));
    }
}
