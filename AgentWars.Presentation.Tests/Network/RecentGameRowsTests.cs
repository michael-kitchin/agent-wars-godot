using AgentWars.Presentation.Network;

namespace AgentWars.Presentation.Tests.Network;

/// <summary>Checks the words and the order of the recent games on the title screen.</summary>
/// <remarks>
/// <para>Purpose: Checks the words and the order of the recent games on the title screen.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecentGameRowsTests
{
    /// <summary>A held token gives Rejoin and no token gives Join.</summary>
    /// <remarks>
    /// <para>Purpose: A held token gives Rejoin and no token gives Join.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARememberedSeatOffersRejoinAndAnyOtherEntryOffersJoin()
    {
        DateTimeOffset now = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
        var rows = RecentGameRows.Of([new("a.example", 47800, "Halyard", now.AddMinutes(-5), true), new("b.example", 47800, "Corsair", now.AddMinutes(-9), false)], now);
        Assert.Equal(["Rejoin", "Join"], rows.Select(row => row.ButtonLabel));
        Assert.Equal([RecentGameAction.Rejoin, RecentGameAction.Join], rows.Select(row => row.Action));
        Assert.Equal("As Halyard · 5 min ago", rows[0].Detail);
    }

    /// <summary>The newest entry is first and keeps its position in the input list.</summary>
    /// <remarks>
    /// <para>Purpose: The newest entry is first and keeps its position in the input list.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNewestEntryComesFirstAndTheIndexPointsBackIntoTheInput()
    {
        DateTimeOffset now = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
        var rows = RecentGameRows.Of([new("old", 1, "A", now.AddDays(-3), false), new("new", 1, "A", now.AddMinutes(-1), false)], now);
        Assert.Equal(["new:1", "old:1"], rows.Select(row => row.Title));
        Assert.Equal([1, 0], rows.Select(row => row.Index));
    }

    /// <summary>The title shows the port only when it is not the usual one.</summary>
    /// <remarks>
    /// <para>Purpose: The title shows the port only when it is not the usual one.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheUsualPortIsLeftOutAndAnIpv6AddressGetsBrackets()
    {
        DateTimeOffset now = DateTimeOffset.UnixEpoch;
        var rows = RecentGameRows.Of([new("host.example", 47800, "A", now, false), new("::1", 5000, "A", now.AddSeconds(-1), false)], now);
        Assert.Equal("host.example", rows[0].Title);
        Assert.Equal("[::1]:5000", rows[1].Title);
    }

    /// <summary>The list is capped at eight rows.</summary>
    /// <remarks>
    /// <para>Purpose: The list is capped at eight rows.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoMoreThanEightRowsAreShown()
    {
        DateTimeOffset now = DateTimeOffset.UnixEpoch;
        var games = Enumerable.Range(0, 12).Select(index => new RecentGameInput("h" + index, 1, "A", now.AddMinutes(-index), false)).ToArray();
        Assert.Equal(8, RecentGameRows.Of(games, now).Length);
    }

    /// <summary>Ago words a time coarsely.</summary>
    /// <remarks>
    /// <para>Purpose: Ago words a time coarsely.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(0, "just now")]
    [InlineData(5, "5 min ago")]
    [InlineData(120, "2 h ago")]
    [InlineData(3000, "2 days ago")]
    [InlineData(-30, "just now")]
    public void AgoCountsMinutesHoursAndDaysAndNeverGoesNegative(int minutes, string expected)
    {
        Assert.Equal(expected, RecentGameRows.Ago(TimeSpan.FromMinutes(minutes)));
    }

    /// <summary>A row has no field that could hold a token.</summary>
    /// <remarks>
    /// <para>Purpose: A row has no field that could hold a token.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoRowTextHoldsATokenOrAnyOtherSecret()
    {
        Assert.DoesNotContain(typeof(RecentGameRow).GetProperties(), property => property.PropertyType == typeof(byte[]));
        Assert.DoesNotContain(typeof(RecentGameInput).GetProperties(), property => property.PropertyType == typeof(byte[]));
    }
}
