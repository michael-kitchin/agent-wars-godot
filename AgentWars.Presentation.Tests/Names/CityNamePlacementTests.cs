using AgentWars.Presentation.Names;

namespace AgentWars.Presentation.Tests.Names;

/// <summary>Tests the placement of city names.</summary>
/// <remarks>
/// <para>Purpose: The reference has no test of <c>flushCityStyleLabelJobs</c>, so these cases state its rules: the size from the cell's width, the lift, the order, and the steps of 17 pixels with a guard of eight.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CityNamePlacementTests
{
    /// <summary>Gives each letter a width of 8 pixels.</summary>
    /// <remarks>
    /// <para>Purpose: The real width needs the fonts.</para>
    /// <para>When to use: By each case.</para>
    /// <para>Expected outcome: Eight times the letters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="style">The style, which this measure ignores.</param>
    private static double Measure(string text, PlaceNameStyle style) => text.Length * 8.0;

    /// <summary>The size follows the cell's width between 14 and 23</summary>
    /// <remarks>
    /// <para>Purpose: Names of bigger cells are bigger</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A span of 40 gives 14, 100 gives 16.5 and 300 gives 23.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSizeFollowsTheCellsWidthBetween14And23()
    {
        Assert.Equal(14.0, CityNamePlacement.FontSize(40));
        Assert.Equal(16.5, CityNamePlacement.FontSize(100), 6);
        Assert.Equal(23.0, CityNamePlacement.FontSize(300));
    }

    /// <summary>A name sits above the middle of its cell</summary>
    /// <remarks>
    /// <para>Purpose: The reference lifts it by 0.155 of the span plus 18 strokes, halved</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: At zoom 2 (scale 1.22) and span 100 the lift is 18.73.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANameSitsAboveTheMiddleOfItsCell()
    {
        DrawnPlaceName name = Assert.Single(CityNamePlacement.Place([new CityNameSpot("a", "Paris", 500, 400, 100)], 2.0, Measure));
        Assert.Equal(500, name.X);
        Assert.Equal(400 - (((100 * 0.155) + (18 * 1.22)) * 0.5), name.Y, 6);
        Assert.Null(name.Kind);
        Assert.Equal(600, name.Style.Weight);
        Assert.True(name.Style.Heavy);
        Assert.Equal(2, name.Style.HaloWidthPx);
    }

    /// <summary>Names that meet step down by 17 pixels, at most eight times</summary>
    /// <remarks>
    /// <para>Purpose: Neighbouring cities must stay readable</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The second name is lower by a whole number of steps of 17 pixels. Eight crowded names stop stepping after 8 steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NamesThatMeetStepDownBy17PixelsAtMostEightTimes()
    {
        CityNameSpot[] spots = [new("a", "Alpha", 500, 400, 100), new("b", "Beta", 500, 401, 100)];
        IReadOnlyList<DrawnPlaceName> placed = CityNamePlacement.Place(spots, 4.0, Measure);
        double stepped = placed[1].Y - placed[0].Y - 1;
        Assert.True(stepped >= 17.0 - 1e-6 && Math.Abs((stepped / 17.0) - Math.Round(stepped / 17.0)) < 1e-6, $"stepped {stepped}");
        CityNameSpot[] crowd = [.. Enumerable.Range(0, 12).Select(index => new CityNameSpot($"c{index}", "Same", 500, 400 + (index * 0.01), 100))];
        IReadOnlyList<DrawnPlaceName> many = CityNamePlacement.Place(crowd, 4.0, Measure);
        Assert.True(many.All(name => name.Y - many[0].Y <= (8 * 17.0) + 0.2));
    }

    /// <summary>Names are placed from the top of the view down</summary>
    /// <remarks>
    /// <para>Purpose: The reference sorts the jobs by y and then x</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A lower cell given first comes second.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NamesArePlacedFromTheTopOfTheViewDown()
    {
        IReadOnlyList<DrawnPlaceName> placed = CityNamePlacement.Place([new CityNameSpot("low", "Low", 100, 500, 100), new CityNameSpot("high", "High", 100, 100, 100)], 4.0, Measure);
        Assert.Equal(["High", "Low"], placed.Select(name => name.Text));
    }
}
