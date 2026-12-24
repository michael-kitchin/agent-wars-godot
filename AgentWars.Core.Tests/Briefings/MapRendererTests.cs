using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Map;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Briefings;

/// <summary>Tests of the map window, projection and renderer pieces.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's tests of the longitude circle, the strategic window and the renderer. The whole drawing is compared with the exported situations elsewhere.</para>
/// <para>When to use: Part of the briefing tests.</para>
/// <para>Expected outcome: Every case holds.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapRendererTests
{
    /// <summary>Makes a state for a hex that shows nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>blankCell</c>.</para>
    /// <para>When to use: By the renderer test.</para>
    /// <para>Expected outcome: A discovered hex of the seat's own side with no units or features.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="water">True for a water hex.</param>
    private static MapCellState Blank(bool water) => new() { IsWater = water, IsDiscovered = true, HasAirport = false, HasSeaport = false, UrbanCount = 0, ControlledByOwn = true, OwnUnits = 0, EnemyUnits = 0 };

    /// <summary>Checks the wrapped difference of two longitudes.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the boundaries of the reference's test.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: 180 stays 180 and -180 becomes 180.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WrappedDifferencesKeepTheHistoricalBoundaries()
    {
        Assert.Equal(-170, LongitudeCircle.WrapDelta(190));
        Assert.Equal(170, LongitudeCircle.WrapDelta(-190));
        Assert.Equal(180, LongitudeCircle.WrapDelta(180));
        Assert.Equal(180, LongitudeCircle.WrapDelta(-180));
    }

    /// <summary>Checks the circular mean.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case of the reference's test.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The mean of no longitudes is 0, of 10 and -10 is 0, and of 170 and -170 is 180.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCircularMeanIsTheVectorMean()
    {
        Assert.Equal(0, LongitudeCircle.CircularMean([]));
        Assert.Equal(0, LongitudeCircle.CircularMean([10, -10]));
        Assert.True(Math.Abs(LongitudeCircle.CircularMean([170, -170]) - 180) < 1e-6);
    }

    /// <summary>Checks that distant seeds make two patches.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of the window test.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Two patches of one hex each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OccupiedHexesFartherThanTheWindowBecomeTwoPatches()
    {
        HexCell left = HexGrid.CellAt(new LatLng(0, 0), 1);
        HexCell right = FarFrom(left);
        ImmutableArray<HexCell> window = StrategicMapWindow.Select([left, right], [left, right], []);
        ImmutableArray<ImmutableArray<HexCell>> patches = StrategicMapWindow.Patches(window);
        Assert.Equal(2, patches.Length);
        Assert.Equal([1, 1], patches.Select(patch => patch.Length));
    }

    /// <summary>Checks that a city is added and an off-map hex is not.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case of the window test.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The unit and the city are in the window, and a hex outside the map list is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACityWithNoUnitIsIncludedAndAHexOutsideTheMapIsNot()
    {
        HexCell unit = HexGrid.CellAt(new LatLng(12, 34), 1);
        HexCell city = FarFrom(unit);
        HexCell outside = HexGrid.CellAt(new LatLng(-40, -100), 1);
        ImmutableArray<HexCell> window = StrategicMapWindow.Select([unit, city], [unit], [city, outside]);
        Assert.Contains(city, window);
        Assert.Contains(unit, window);
        Assert.DoesNotContain(outside, window);
    }

    /// <summary>Checks that no seed returns the whole map.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case of the window test.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The window is the map's list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmptySeedListReturnsEveryMapHex()
    {
        HexCell[] cells = [HexGrid.CellAt(new LatLng(0, 0), 1), HexGrid.CellAt(new LatLng(30, 30), 1)];
        Assert.Equal(cells, StrategicMapWindow.Select(cells, [], []));
    }

    /// <summary>Checks the overlay glyphs and the displaced features line.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the renderer test. Bare land is x-, bare water is .-, own units show a star and cover a feature that the footnote then names. The first-row indent of cropped battle grids has no counterpart in the port.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's glyphs and footnote.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRendererUsesTheReferencesGlyphs()
    {
        HexCell[] cells = [.. HexGrid.Disk(HexGrid.CellAt(new LatLng(10, 10), 1), 1).Take(5)];
        ImmutableArray<MapGridCell> grid =
        [
            new(cells[0], "AA", 0, 0, 0, 0),
            new(cells[1], "AB", 0, 1, 0, 1),
            new(cells[2], "AC", 0, 2, 0, 2),
            new(cells[3], "AD", 0, 3, 0, 3),
            new(cells[4], "AE", 1, 0, 1, 0),
        ];
        Dictionary<HexCell, MapCellState> states = new()
        {
            [cells[0]] = Blank(false),
            [cells[1]] = Blank(true),
            [cells[2]] = Blank(false) with { OwnUnits = 1 },
            [cells[3]] = Blank(false) with { OwnUnits = 1, HasAirport = true },
            [cells[4]] = Blank(false),
        };
        RenderedMap rendered = MapRenderer.Render(new MapGrid(grid, 2, 4), states);
        string[] lines = rendered.Text.Split('\n');
        Assert.Equal("AA AB AC AD", lines[0]);
        Assert.Equal("x- .- x* x*", lines[1]);
        Assert.Equal(" AE", lines[2]);
        Assert.Equal(" x-", lines[3]);
        Assert.Equal([("AD", "A")], rendered.Displaced);
    }

    /// <summary>Checks the line for a seat with no units.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the no-units fallback.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The note replaces the map and no fence is written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AViewWithNoUnitsShowsTheFallbackNote()
    {
        ExportedAiMatch match = ExportedAi.Match("europe");
        (GameMap map, MatchState start) = AiStates.Start(match);
        string[] names = AiStates.NamesOf(match);
        ExportedAiStep step = ExportedConsultations.Consultations(match).First();
        MatchState state = AiStates.Build(map, start, names, step.Before) with { Units = [] };
        CommanderView view = CommanderView.For(map, state, state.Seats[0].Id);
        string text = OperationalMapSection.Build(view, [], false);
        Assert.Contains("(No units — map not rendered.)", text, StringComparison.Ordinal);
        Assert.DoesNotContain("```", text, StringComparison.Ordinal);
    }

    /// <summary>Finds a hex that the window radius does not reach from another.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>cellBeyondRadius</c>.</para>
    /// <para>When to use: By the window tests.</para>
    /// <para>Expected outcome: A hex outside the disk of the window radius plus one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The hex.</param>
    private static HexCell FarFrom(HexCell origin)
    {
        HashSet<HexCell> near = [.. HexGrid.Disk(origin, StrategicMapWindow.Radius + 1)];
        return HexGrid.Disk(origin, StrategicMapWindow.Radius + 3).First(cell => !near.Contains(cell));
    }
}
