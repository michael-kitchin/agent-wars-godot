using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Commanders;

namespace AgentWars.Presentation.Tests.Commanders;

/// <summary>Checks the tool group cells and the AI activity log that the Commanders tab shows.</summary>
/// <remarks>
/// <para>Purpose: The counts, the limit, the filter and the tags must read as the reference reads, and a line must stay plain text.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The cells hold sums over the commanders, and the log keeps the newest 10,000 lines.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ActivityLogAndToolGroupsTests
{
    /// <summary>A line with no seat.</summary>
    private static ActivityLine Plain(string text) => new(new DateTimeOffset(2026, 12, 14, 15, 4, 5, TimeSpan.Zero), null, null, null, text, false);

    /// <summary>A line of a seat.</summary>
    private static ActivityLine Of(int seat, int turn, string text) => new(new DateTimeOffset(2026, 12, 14, 15, 4, 5, TimeSpan.Zero), new SeatId(seat), turn, "E. Turkey", text, false);

    /// <summary>Every cell has the reference's tip, and an unknown id has none.</summary>
    /// <remarks>
    /// <para>Purpose: A new group must not invent a tip.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each cell of the model has a tip, and an unknown id gives null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryCellHasATip()
    {
        Assert.All(ToolGroupsModel.Start.Cells, cell => Assert.False(string.IsNullOrWhiteSpace(ToolGroupTips.Of(cell.Id))));
        Assert.Null(ToolGroupTips.Of("nonsense"));
    }

    /// <summary>Every group and Events start on, with no use counted.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing is locked at the start.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The cells are the registry groups and then Events, all on and 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AllGroupsStartOnAndEventsComesLast()
    {
        ImmutableArray<ToolCell> cells = ToolGroupsModel.Start.Cells;
        Assert.Equal("events", cells[^1].Id);
        Assert.Equal("Events", cells[^1].Label);
        Assert.All(cells, cell => Assert.True(cell.On));
        Assert.All(cells, cell => Assert.Equal(0, cell.Count));
        Assert.Equal(cells.Length - 1, ToolGroupsModel.Start.Groups.Length);
        Assert.True(ToolGroupsModel.Start.EventsOn);
    }

    /// <summary>A press turns a group off and on again.</summary>
    /// <remarks>
    /// <para>Purpose: The count is a switch.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only that group changes, an unknown id changes nothing, and Events is its own cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PressingACellSwitchesItAndOnlyIt()
    {
        ToolGroupsModel off = ToolGroupsModel.Start.Toggle("memory");
        Assert.False(off.Cells.Single(cell => cell.Id == "memory").On);
        Assert.DoesNotContain("memory", off.Groups);
        Assert.Equal(ToolGroupsModel.Start.Groups.Length - 1, off.Groups.Length);
        Assert.All(off.Cells.Where(cell => cell.Id != "memory"), cell => Assert.True(cell.On));
        Assert.True(off.Toggle("memory").Cells.Single(cell => cell.Id == "memory").On);
        Assert.Same(ToolGroupsModel.Start, ToolGroupsModel.Start.Toggle("nonsense"));
        ToolGroupsModel quiet = ToolGroupsModel.Start.Toggle("events");
        Assert.False(quiet.EventsOn);
        Assert.Equal(ToolGroupsModel.Start.Groups, quiet.Groups);
    }

    /// <summary>The count of a cell sums the commanders that reported.</summary>
    /// <remarks>
    /// <para>Purpose: The cell shows the uses by all commanders in the present consult.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A later report of a seat replaces its earlier one, and an unchanged report keeps the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACountIsTheSumOverTheCommanders()
    {
        ToolGroupsModel model = ToolGroupsModel.Start
            .Counted(new SeatId(2), ImmutableDictionary<string, int>.Empty.Add("planning", 3).Add("orders", 1))
            .Counted(new SeatId(3), ImmutableDictionary<string, int>.Empty.Add("planning", 4));
        Assert.Equal(7, model.Cells.Single(cell => cell.Id == "planning").Count);
        Assert.Equal(1, model.Cells.Single(cell => cell.Id == "orders").Count);
        Assert.Equal(0, model.Cells.Single(cell => cell.Id == "memory").Count);
        ToolGroupsModel reset = model.Counted(new SeatId(2), ImmutableDictionary<string, int>.Empty);
        Assert.Equal(4, reset.Cells.Single(cell => cell.Id == "planning").Count);
        Assert.Same(reset, reset.Counted(new SeatId(2), ImmutableDictionary<string, int>.Empty));
    }

    /// <summary>The log keeps the newest 10,000 lines.</summary>
    /// <remarks>
    /// <para>Purpose: A long match of six models cannot slow the client.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The oldest lines are gone, the newest are last, and the dropped count says how many.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALogKeepsTheNewestLines()
    {
        ActivityLog log = ActivityLog.Empty;
        for (int line = 0; line < ActivityLog.Limit + 5; line++)
        {
            log = log.Add(Plain("line " + line));
        }

        Assert.Equal(ActivityLog.Limit, log.Lines.Count);
        Assert.Equal(5, log.Dropped);
        Assert.EndsWith("line 5", log.Lines[0].Text, StringComparison.Ordinal);
        Assert.EndsWith("line " + (ActivityLog.Limit + 4), log.Lines[^1].Text, StringComparison.Ordinal);
    }

    /// <summary>A chosen commander shows only its own lines.</summary>
    /// <remarks>
    /// <para>Purpose: Lines with no side are hidden while one is chosen.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: All shows everything. A seat shows that seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFilterHidesLinesWithNoSeat()
    {
        ActivityLog log = ActivityLog.Empty.Add(Plain("stopped")).Add(Of(2, 7, "a")).Add(Of(3, 7, "b")).Add(Of(2, 8, "c"));
        Assert.Equal(4, log.Shown(null).Count());
        ActivityLine[] two = [.. log.Shown(new SeatId(2))];
        Assert.Equal(2, two.Length);
        Assert.All(two, line => Assert.Equal(new SeatId(2), line.Seat));
        Assert.Empty(log.Shown(new SeatId(5)));
    }

    /// <summary>A consultation line starts with the turn tag and the name.</summary>
    /// <remarks>
    /// <para>Purpose: The log says which commander and which turn a line belongs to.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: "T7 E. Turkey" follows the time, and a line with no seat has neither.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATagNamesTheTurnAndTheSeat()
    {
        string tagged = Of(2, 7, "AI planning complete in 12 ms: 3 moves").Text;
        Assert.Contains(" T7 E. Turkey AI planning complete in 12 ms: 3 moves", tagged, StringComparison.Ordinal);
        Assert.DoesNotContain("T7", Plain("Opponent planning stopped.").Text, StringComparison.Ordinal);
        Assert.EndsWith(" Opponent planning stopped.", Plain("Opponent planning stopped.").Text, StringComparison.Ordinal);
        Assert.DoesNotContain(" T", new ActivityLine(DateTimeOffset.UtcNow, new SeatId(2), null, null, "x", false).Text.Split(' ', 2)[1], StringComparison.Ordinal);
    }

    /// <summary>Markup in a line is kept as written.</summary>
    /// <remarks>
    /// <para>Purpose: A model can write any text into a line.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The text holds the brackets unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALineThatLooksLikeMarkupStaysText()
    {
        const string Tricky = "[b]bold[/b] [url=x]link[/url] [color=red]";
        Assert.EndsWith(Tricky, Of(2, 1, Tricky).Text, StringComparison.Ordinal);
    }
}
