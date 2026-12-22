using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Tests the words of the Load panel's rows and the Continue entry.</summary>
/// <remarks>
/// <para>Purpose: Proves each form of "when", each form of "who", the Finished mark, and the day boundary in a non-zero offset.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SavedMatchRowsTests
{
    /// <summary>The present of every test: 00:30 on Dec 21, in an offset of minus five hours.</summary>
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 0, 30, 0, TimeSpan.FromHours(-5));

    /// <summary>Makes a file input saved a number of minutes before now.</summary>
    private static SavedMatchFileInput File(double minutesAgo, int humans = 1, int ai = 2, bool finished = false) =>
        new("Western Europe", 12, finished, humans, ai, Now.ToUniversalTime().AddMinutes(-minutesAgo));

    /// <summary>The heading names the map and the turn, and each form of "when" and "who" reads as planned.</summary>
    [Fact]
    public void RowsSayMapTurnWhenAndWho()
    {
        var rows = SavedMatchRows.Rows(
            [File(0.5), File(20), File(40), File(60 * 30), File(60 * 24 * 12, humans: 3, ai: 1), File(5, humans: 0, ai: 4, finished: true)],
            Now);

        Assert.Equal("Western Europe · turn 12", rows[0].Heading);
        Assert.Equal(["Now · solo", "12:10 AM · solo", "Yesterday · solo", "Dec 19 · solo", "Dec 9 · 3 humans, 1 AI", "12:25 AM · observed · Finished"], rows.Select(row => row.Detail));
        Assert.Equal([0, 1, 2, 3, 4, 5], rows.Select(row => row.Index));
    }

    /// <summary>A save a minute before local midnight is Yesterday, and one just after is today.</summary>
    [Fact]
    public void TheDayChangesAtLocalMidnightInTheNowOffset()
    {
        Assert.Equal("Yesterday · solo", SavedMatchRows.Rows([File(31)], Now)[0].Detail);
        Assert.Equal("12:01 AM · solo", SavedMatchRows.Rows([File(29)], Now)[0].Detail);
    }

    /// <summary>An empty list has its sentence, and Continue takes the map, the turn and the time.</summary>
    [Fact]
    public void TheEmptyListAndTheContinueEntry()
    {
        Assert.Equal("No saved matches yet.", SavedMatchRows.Empty);
        Assert.Empty(SavedMatchRows.Rows([], Now));
        ContinueEntry entry = SavedMatchRows.ContinueOf(File(90));
        Assert.Equal(new ContinueEntry("Western Europe", 12, Now.ToUniversalTime().AddMinutes(-90)), entry);
    }
}
