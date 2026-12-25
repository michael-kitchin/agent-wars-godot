using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Build;

/// <summary>Tests the rules of the Build tab's footer.</summary>
/// <remarks>
/// <para>Purpose: The two buttons must never differ in width.</para>
/// <para>When to use: After a change to the footer.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BuildTabFooterTests
{
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    public BuildTabFooterTests(MapFixture maps) => _maps = maps;

    /// <summary>The wider of the two decides, whichever it is.</summary>
    [Theory]
    [InlineData(80, 120, 120)]
    [InlineData(120, 80, 120)]
    [InlineData(90, 90, 90)]
    public void TheWiderDecides(double first, double second, double expected) => Assert.Equal(expected, BuildTabFooter.SharedWidth(first, second));

    /// <summary>Select All counts the listed build hexes, follows the filter and leaves the hire-only ones out.</summary>
    [Fact]
    public void SelectAllCountsTheListedBuildHexes()
    {
        (BuildTabModel model, _) = Start();
        int builds = model.Rows.Count(row => row.IsBuildHex);

        Assert.Equal($"Select All ({builds})", BuildTabFooter.Of(BuildTabState.Start, model, false).SelectAll);
        BuildTabState paused = BuildTabState.Start.Choose(BuildTabFilter.Paused);
        Assert.Equal(model.Shown(BuildTabFilter.Paused).Count(row => row.IsBuildHex), paused.SelectAllCount(model));
        BuildTabState hire = BuildTabState.Start.Choose(BuildTabFilter.Hire);
        Assert.Equal(model.Shown(BuildTabFilter.Hire).Count(row => row.IsBuildHex), hire.SelectAllCount(model));
        Assert.True(hire.SelectAllCount(model) < model.Shown(BuildTabFilter.Hire).Length);
    }

    /// <summary>A disabled button keeps its plain label, during playback too.</summary>
    [Fact]
    public void DisabledButtonsReadTheirPlainWords()
    {
        (BuildTabModel model, _) = Start();
        BuildTabState two = BuildTabState.Start with { Selected = [model.Rows[0].Cell, model.Rows[1].Cell] };

        Assert.Equal("Edit Selected (2)", BuildTabFooter.Of(two, model, false).EditSelected);
        Assert.Equal(BuildTabFooter.EditSelectedWord, BuildTabFooter.Of(two, model, true).EditSelected);
        Assert.Equal(BuildTabFooter.EditSelectedWord, BuildTabFooter.Of(BuildTabState.Start, model, false).EditSelected);
        BuildTabModel none = BuildTabModel.FromRows(model.Summary, []);
        BuildTabFooterLabels empty = BuildTabFooter.Of(two, none, false);
        Assert.Equal((BuildTabFooter.EditSelectedWord, BuildTabFooter.SelectAllWord), (empty.EditSelected, empty.SelectAll));
    }

    /// <summary>A label has a count exactly when its button is enabled.</summary>
    [Theory]
    [InlineData(BuildTabFilter.All, 0, false)]
    [InlineData(BuildTabFilter.All, 2, false)]
    [InlineData(BuildTabFilter.All, 2, true)]
    [InlineData(BuildTabFilter.Idle, 1, false)]
    [InlineData(BuildTabFilter.Hire, 0, false)]
    public void ACountShowsExactlyWhileEnabled(BuildTabFilter filter, int selected, bool playing)
    {
        (BuildTabModel model, _) = Start();
        var state = new BuildTabState(filter, [.. model.Rows.Where(row => row.IsBuildHex).Take(selected).Select(row => row.Cell)]);

        BuildTabFooterLabels labels = BuildTabFooter.Of(state, model, playing);

        Assert.Equal(labels.EditEnabled, labels.EditSelected.Contains('(', StringComparison.Ordinal));
        Assert.Equal(labels.SelectAllEnabled, labels.SelectAll.Contains('(', StringComparison.Ordinal));
    }

    // A model of seat 1's opening with one hire-only hex.
    private (BuildTabModel Model, HexCell HireOnly) Start()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchView view = OpeningMatch.ViewOf(map, state, 1);
        var context = new HexTooltipContext(map, PlanningState.From(map, view), new SeatId(1), HexCodes.For(map));
        HexCell other = map.Hexes.Keys.Order().First(cell => !BuildMarkers.IsBuildHex(context, cell));
        return (BuildTabModel.Create(context, view, new HashSet<HexCell> { other }), other);
    }

    /// <summary>A small, negative or missing width gives the button floor.</summary>
    [Theory]
    [InlineData(1, 2)]
    [InlineData(-5, double.NaN)]
    public void TheFloorHolds(double first, double second) => Assert.Equal(ChromeMetrics.ButtonSide, BuildTabFooter.SharedWidth(first, second));
}
