using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Tests the home choices, the region randomizer and the minimap outline rule.</summary>
/// <remarks>
/// <para>Purpose: A taken home must show with the holder's name and stay listed, the randomizer must pick a region and homes, and the minimap's outline must hide when the whole map is in view.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HomeChoiceTests
{
    /// <summary>A global map and two regions.</summary>
    private static ImmutableArray<MapSummary> Maps =>
    [
        new("global", "Global", 6, [.. Enumerable.Range(1, 8).Select(number => new HomeSummary($"g{number}", $"Home {number}"))]),
        new("western_europe", "Western Europe", 3, [.. Enumerable.Range(1, 4).Select(number => new HomeSummary($"w{number}", $"Region {number}"))]),
        new("south_asia", "South Asia", 3, [.. Enumerable.Range(1, 4).Select(number => new HomeSummary($"s{number}", $"Area {number}"))]),
    ];

    /// <summary>A home held by another row is listed, marked taken and named after the holder.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows it disabled with the row's name instead of hiding it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: All homes are listed. The one of the other row is taken with text that names it, and the row's own home is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATakenHomeIsListedAndNamed()
    {
        LobbyModel model = LobbyModel.Create(Maps);
        ImmutableArray<HomeChoice> choices = model.HomeChoices(0);
        Assert.Equal(8, choices.Length);
        Assert.False(choices[0].IsTaken);
        HomeChoice taken = choices[1];
        Assert.True(taken.IsTaken);
        Assert.StartsWith("Home 2 · ", taken.Text, StringComparison.Ordinal);
        Assert.Equal("Home 3", choices[2].Text);
    }

    /// <summary>The randomizer picks a region that is not the global map and gives every row a free home.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's Region button picks any listed region, the current one included.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The chosen map is a region, and the rows' homes differ and belong to it. Choosing the current region again is allowed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RandomRegionPicksARegionAndHomes()
    {
        LobbyModel model = LobbyModel.Create(Maps);
        LobbyModel picked = model.RandomRegion(count => count - 1);
        Assert.Equal("south_asia", picked.Map!.Id);
        Assert.Equal(picked.Rows.Length, picked.Rows.Select(row => row.HomeId).Distinct().Count());
        Assert.All(picked.Rows, row => Assert.StartsWith("s", row.HomeId, StringComparison.Ordinal));
        Assert.Equal("south_asia", picked.RandomRegion(count => count - 1).Map!.Id);
    }

    /// <summary>The minimap outline hides when the view spans most of the picture.</summary>
    /// <remarks>
    /// <para>Purpose: The reference hides the viewport rectangle when the main span reaches 92 percent of the minimap's.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A small box shows, a box that is wide and tall enough is hidden, and the sum of width and height is what counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOutlineHidesWhenTheWholeMapIsInView()
    {
        (double, double)[] small = [(10, 10), (50, 10), (50, 40), (10, 40)];
        (double, double)[] whole = [(0, 0), (200, 0), (200, 100), (0, 100)];
        (double, double)[] wide = [(0, 20), (200, 20), (200, 40), (0, 40)];
        Assert.False(MinimapOutline.CoversWholeMap(small, 200, 100));
        Assert.True(MinimapOutline.CoversWholeMap(whole, 200, 100));
        Assert.True(MinimapOutline.CoversWholeMap([(0, 0), (190, 0), (190, 95), (0, 95)], 200, 100));
        Assert.False(MinimapOutline.CoversWholeMap(wide, 200, 100));
    }
}
