using System.Globalization;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Names;
using static AgentWars.Presentation.Tests.Names.PlaceNameTestData;

namespace AgentWars.Presentation.Tests.Names;

/// <summary>Tests the whole frame of names.</summary>
/// <remarks>
/// <para>Purpose: Which kinds show at each view of both maps and at three window heights, that a frame is repeatable and steady when the view pans a little, that nothing meets a city name or a reserved box, that the frame equals the port without them, and that names show on both sides of the antimeridian. The text's width is fixed for each letter, because the real one needs the fonts.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PlaceNameFrameTests
{
    /// <summary>The meters of the equator, as the map's zoom uses them.</summary>
    /// <remarks>
    /// <para>Purpose: To turn the world widths of the maps into units per meter.</para>
    /// <para>When to use: By <see cref="LevelAt"/>.</para>
    /// <para>Expected outcome: 40075016.6856.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double EquatorMeters = 40075016.6856;

    /// <summary>Gives each letter a width of 0.6 of the size.</summary>
    /// <remarks>
    /// <para>Purpose: A fixed width for each letter, as the plan asks.</para>
    /// <para>When to use: By each case.</para>
    /// <para>Expected outcome: The width of the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="style">The style.</param>
    private static double Measure(string text, PlaceNameStyle style) => text.Length * style.SizePx * 0.6;

    /// <summary>Gives the level of a camera distance on a map whose 360 degrees are a given width.</summary>
    /// <remarks>
    /// <para>Purpose: The world widths of the plan: about 479 for the global map and 3,354 for Western Europe.</para>
    /// <para>When to use: By the zoom-table case.</para>
    /// <para>Expected outcome: The level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance.</param>
    /// <param name="worldWidth">The world width in units.</param>
    /// <param name="isDetail">Whether the detail view is on.</param>
    private static MapDetailLevel LevelAt(double distance, double worldWidth, bool isDetail) => MapDetailLevel.At(distance, worldWidth / EquatorMeters, isDetail);

    /// <summary>Builds the input of a frame with the projection of the 200-unit tests.</summary>
    /// <remarks>
    /// <para>Purpose: Latitude is y and longitude is x, shifted by the pan.</para>
    /// <para>When to use: By each case.</para>
    /// <para>Expected outcome: An input with no city and no reserved box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The level.</param>
    /// <param name="view">The view.</param>
    /// <param name="features">The features.</param>
    /// <param name="pan">The pan in pixels, added to x.</param>
    private static PlaceNameFrameInput Input(MapDetailLevel level, PlaceNameView view, PlaceNameFeature[] features, double pan = 0) => new()
    {
        Level = level,
        View = view,
        Geography = new GeographicView(-5000, -5000, 5000, 5000),
        Features = features,
        Project = (latitude, longitude) => (longitude + pan, latitude),
        MeasureText = Measure,
        Cities = [],
        Reserved = [],
        Memory = PlaceNameMemory.Empty,
    };

    /// <summary>The kinds of every view follow the zoom table at three window heights</summary>
    /// <remarks>
    /// <para>Purpose: Which names show must not depend on the window</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Global and Western Europe at wide, middle, close and closest, heights 720, 1080 and 1440.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheKindsOfEveryViewFollowTheZoomTableAtThreeWindowHeights()
    {
        PlaceNameFeature[] features =
        [
            Feature("continent", PlaceNameKind.Continent, [Anchor(500, 100, 1e7)], null, 0),
            Feature("country", PlaceNameKind.Country, [Anchor(500, 250, 1e7)], null, 0),
            Feature("state", PlaceNameKind.State, [Anchor(500, 400, 1e7)], null, 0),
            Feature("ocean", PlaceNameKind.Ocean, [Anchor(500, 550, 1e7)], null, 0),
            Feature("major", PlaceNameKind.MajorWater, [Anchor(500, 700, 1e7)], null, 0),
            Feature("minor", PlaceNameKind.MinorWater, [Anchor(500, 850, 1e7)], null, 0),
        ];
        PlaceNameKind[] onlyBroad = [PlaceNameKind.Continent, PlaceNameKind.Ocean];
        PlaceNameKind[] withCountries = [PlaceNameKind.Continent, PlaceNameKind.Country, PlaceNameKind.Ocean, PlaceNameKind.MajorWater];
        PlaceNameKind[] inDetail = [PlaceNameKind.Country, PlaceNameKind.State, PlaceNameKind.MajorWater, PlaceNameKind.MinorWater];
        (double World, double Distance, bool IsDetail, PlaceNameKind[] Expected)[] views =
        [
            (479, 208, false, onlyBroad), (479, 104, false, withCountries), (479, 60, false, withCountries), (479, 20, true, inDetail),
            (3354, 220, false, withCountries), (3354, 110, false, withCountries), (3354, 60, false, withCountries), (3354, 20, true, inDetail),
        ];
        foreach ((double world, double distance, bool isDetail, PlaceNameKind[] expected) in views)
        {
            foreach (double height in new[] { 720.0, 1080.0, 1440.0 })
            {
                PlaceNameFrameResult result = PlaceNameFrame.Work(Input(LevelAt(distance, world, isDetail), new PlaceNameView(1920, height), features));
                Assert.Equal(expected.OrderBy(kind => kind), result.Names.Select(name => name.Kind!.Value).Distinct().OrderBy(kind => kind));
            }
        }
    }

    /// <summary>Builds a seeded set of country features, each with three anchors.</summary>
    /// <remarks>
    /// <para>Purpose: A crowd for the steadiness cases.</para>
    /// <para>When to use: By the cases of repeatability and panning.</para>
    /// <para>Expected outcome: 80 features on a 1,800 by 900 field.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static PlaceNameFeature[] Crowd()
    {
        var random = new Random(7);
        return [.. Enumerable.Range(0, 80).Select(index => Feature(
            $"adm0:{index:D3}", PlaceNameKind.Country,
            [.. Enumerable.Range(0, 3).Select(_ => Anchor(60 + (random.NextDouble() * 900), 60 + (random.NextDouble() * 1800), 1e7))],
            $"Name{index}", 0))];
    }

    /// <summary>Two runs of the same view give the same names</summary>
    /// <remarks>
    /// <para>Purpose: A frame is a pure function</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Equal text, places and styles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoRunsOfTheSameViewGiveTheSameNames()
    {
        PlaceNameFrameInput input = Input(LevelAt(60, 479, false), new PlaceNameView(1920, 1080), Crowd());
        Assert.Equal(PlaceNameFrame.Work(input).Names, PlaceNameFrame.Work(input).Names);
    }

    /// <summary>After a pan of 10 pixels at least 90 percent of the names keep their anchor</summary>
    /// <remarks>
    /// <para>Purpose: Names must not jump while the camera pans slowly</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Counts the names of both frames with the same anchor index.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AfterAPanOf10PixelsAtLeast90PercentOfTheNamesKeepTheirAnchor()
    {
        MapDetailLevel level = LevelAt(60, 479, false);
        var view = new PlaceNameView(1920, 1080);
        PlaceNameFeature[] crowd = Crowd();
        PlaceNameFrameResult first = PlaceNameFrame.Work(Input(level, view, crowd));
        PlaceNameFrameResult second = PlaceNameFrame.Work(Input(level, view, crowd, 10) with { Memory = first.Memory });
        string[] shared = [.. first.Memory.Anchors.Keys.Where(second.Memory.Anchors.ContainsKey)];
        Assert.NotEmpty(shared);
        int kept = shared.Count(key => first.Memory.Anchors[key] == second.Memory.Anchors[key]);
        Assert.True(kept >= shared.Length * 0.9, $"{kept} of {shared.Length} kept their anchor");
    }

    /// <summary>No name meets a reserved box or a city name</summary>
    /// <remarks>
    /// <para>Purpose: Other labels on the map must stay readable</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every drawn place name is more than 2 pixels from each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoNameMeetsAReservedBoxOrACityName()
    {
        MapDetailLevel level = LevelAt(60, 479, false) with { IsDetail = true };
        PlaceNameBox[] reserved = [new(600, 300, 300, 120), new(1200, 600, 400, 200)];
        CityNameSpot[] cities = [new("a", "Capital", 900, 450, 120), new("b", "Harbour", 400, 700, 140)];
        PlaceNameFrameResult result = PlaceNameFrame.Work(Input(level, new PlaceNameView(1920, 1080), Crowd()) with { Reserved = reserved, Cities = cities });
        DrawnPlaceName[] places = [.. result.Names.Where(name => name.Kind is not null)];
        DrawnPlaceName[] cityNames = [.. result.Names.Where(name => name.Kind is null)];
        Assert.Equal(2, cityNames.Length);
        Assert.NotEmpty(places);
        foreach (DrawnPlaceName place in places)
        {
            Assert.DoesNotContain(reserved.Concat(cityNames.Select(city => city.Box)), box => place.Box.Meets(box, PlaceNameFrame.ClearancePx));
        }
    }

    /// <summary>Without city names and reserved boxes the frame equals the port</summary>
    /// <remarks>
    /// <para>Purpose: Our last step must not change the reference's result</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The names, places and shifts equal PlaceNamePlacement, PlaceNameNudge and WaterNamePlacement run by hand.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithoutCityNamesAndReservedBoxesTheFrameEqualsThePort()
    {
        MapDetailLevel level = LevelAt(60, 479, false);
        var view = new PlaceNameView(1920, 1080);
        PlaceNameFeature[] features = [.. Crowd(), Feature("ocean", PlaceNameKind.Ocean, [Anchor(500, 900, 1e7)], "Pacific", 0), Feature("sea", PlaceNameKind.MajorWater, [Anchor(500, 905, 1e7)], "Gulf", 0)];
        PlaceNameFrameInput input = Input(level, view, features);
        PlaceNameInput land = new()
        {
            Features = features,
            Kinds = [.. PlaceNameRules.VisibleLandKinds(level.Zoom, false)],
            Zoom = level.Zoom,
            View = view,
            Project = input.Project,
            Measure = feature => (Measure(PlaceNameRules.DisplayText(feature), PlaceNameRules.StyleForView(feature.Kind, level.Zoom, false)), PlaceNameRules.StyleForView(feature.Kind, level.Zoom, false).SizePx),
            PreviousAnchors = new Dictionary<string, int>(),
        };
        IReadOnlyList<PlacedPlaceName> nudged = PlaceNameNudge.NudgeBroad(PlaceNamePlacement.Place(land), view, new Dictionary<string, PlaceNameShift>());
        IReadOnlyList<PlacedPlaceName> water = WaterNamePlacement.Settle(PlaceNamePlacement.ChooseAnchors(land with { Kinds = [.. PlaceNameRules.VisibleWaterKinds(level.Zoom, false)] }), view, [.. nudged.Select(label => label.Box)], new Dictionary<string, PlaceNameShift>());
        string[] expected = [.. nudged.Concat(water).Select(label => string.Create(CultureInfo.InvariantCulture, $"{label.FeatureId}@{label.X};{label.Y}"))];
        string[] actual = [.. PlaceNameFrame.Work(input).Names.Select(name => string.Create(CultureInfo.InvariantCulture, $"{name.Key}@{name.X};{name.Y}"))];
        Assert.Equal(expected.Order(StringComparer.Ordinal), actual.Order(StringComparer.Ordinal));
    }

    /// <summary>A state with the name of a city in view is not drawn</summary>
    /// <remarks>
    /// <para>Purpose: The city's name already says it</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only the other state is drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStateWithTheNameOfACityInViewIsNotDrawn()
    {
        MapDetailLevel level = LevelAt(20, 479, true);
        PlaceNameFeature[] states = [Feature("s1", PlaceNameKind.State, [Anchor(300, 300, 1e7)], "Paris", 0), Feature("s2", PlaceNameKind.State, [Anchor(300, 900, 1e7)], "Lyon", 0)];
        PlaceNameFrameResult result = PlaceNameFrame.Work(Input(level, new PlaceNameView(1920, 1080), states) with { Cities = [new CityNameSpot("c", "Paris", 1500, 800, 100)] });
        Assert.Equal(["s2"], result.Names.Where(name => name.Kind == PlaceNameKind.State).Select(name => name.Key));
    }

    /// <summary>On the global map centered at 180 degrees names show on both sides of the meridian</summary>
    /// <remarks>
    /// <para>Purpose: The map repeats, and a name shows on the copy of the land in view</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A country at 175 and one at minus 175 are both drawn, either side of the middle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnTheGlobalMapCenteredAt180DegreesNamesShowOnBothSidesOfTheMeridian()
    {
        PlaceNameFeature[] features =
        [
            Feature("east", PlaceNameKind.Country, [Anchor(0, 175, 1e7)], "East", 0),
            Feature("west", PlaceNameKind.Country, [Anchor(0, -175, 1e7)], "West", 0),
        ];
        PlaceNameFrameInput input = Input(LevelAt(60, 479, false), new PlaceNameView(1920, 1080), features) with
        {
            Geography = new GeographicView(150, -60, 210, 60),
            Project = (latitude, longitude) =>
            {
                double aligned = longitude + (Math.Round((180 - longitude) / 360) * 360);
                return (960 + ((aligned - 180) * 20), 540 - (latitude * 5));
            },
        };
        DrawnPlaceName[] names = [.. PlaceNameFrame.Work(input).Names];
        Assert.Equal(2, names.Length);
        Assert.True(names.Single(name => name.Key == "east").X < 960);
        Assert.True(names.Single(name => name.Key == "west").X > 960);
    }
}
