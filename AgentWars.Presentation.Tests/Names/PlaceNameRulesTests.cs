using AgentWars.Presentation.Names;
using static AgentWars.Presentation.Tests.Names.PlaceNameTestData;

namespace AgentWars.Presentation.Tests.Names;

/// <summary>Tests which names show and how they are written, ported from <c>mapLabelRules.test.ts</c> and the rule cases of <c>mapLabelPlacement.test.ts</c>.</summary>
/// <remarks>
/// <para>Purpose: Keeps the zoom rules of the names equal to the reference's. Where a case names one of Electron's changed values (state 11 px, large sea 9.75 px, small water 8.25 px, the opacities 0.8 and 0.6), it uses this client's value and says so.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PlaceNameRulesTests
{
    /// <summary>A broad name is drawn half again as large beside the smaller names</summary>
    /// <remarks>
    /// <para>Purpose: A continent grows when countries are drawn with it, and a country when states are</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Continent 18 below zoom 4 and in the detail view and 27 from zoom 4. Country 13 on the main map and 19.5 in the detail view. State 12 (Electron 11). The rest of the style stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABroadNameIsDrawnHalfAgainAsLargeBesideTheSmallerNames()
    {
        Assert.Equal(18, PlaceNameRules.StyleForView(PlaceNameKind.Continent, 3, false).SizePx);
        Assert.Equal(27, PlaceNameRules.StyleForView(PlaceNameKind.Continent, 4, false).SizePx);
        Assert.Equal(18, PlaceNameRules.StyleForView(PlaceNameKind.Continent, 7, true).SizePx);
        Assert.Equal(13, PlaceNameRules.StyleForView(PlaceNameKind.Country, 5.25, false).SizePx);
        Assert.Equal(13, PlaceNameRules.StyleForView(PlaceNameKind.Country, 7, false).SizePx);
        Assert.Equal(19.5, PlaceNameRules.StyleForView(PlaceNameKind.Country, 7, true).SizePx);
        Assert.Equal(12, PlaceNameRules.StyleForView(PlaceNameKind.State, 7, true).SizePx);
        AssertSameButSize(PlaceNameRules.StyleForView(PlaceNameKind.Country, 5.25, false), PlaceNameRules.StyleForView(PlaceNameKind.Country, 7, true));
        AssertSameButSize(PlaceNameRules.StyleForView(PlaceNameKind.Continent, 3, false), PlaceNameRules.StyleForView(PlaceNameKind.Continent, 4, false));
    }

    /// <summary>State names are read over city blocks, so they alone of the place names are heavy.</summary>
    /// <remarks>
    /// <para>Purpose: A state name is heavier, with a wider and opaque halo.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The state style is heavy with a halo of 2 px, the rest are not, and a heavy name's halo is opaque.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStateNameIsHeavyWithAnOpaqueHalo()
    {
        PlaceNameStyle state = PlaceNameRules.StyleForView(PlaceNameKind.State, 7, true);
        PlaceNameStyle country = PlaceNameRules.StyleForView(PlaceNameKind.Country, 7, true);
        var ink = new PlaceNameInk(default, default, 0.85);

        Assert.True(state.Heavy);
        Assert.Equal(2, state.HaloWidthPx);
        Assert.False(country.Heavy);
        Assert.Equal(1.0, state.HaloOpacity(ink));
        Assert.Equal(0.85, country.HaloOpacity(ink));
    }

    /// <summary>Checks that two styles differ only in size.</summary>
    /// <remarks>
    /// <para>Purpose: The reference compares weight, spacing, halo and capitals one by one.</para>
    /// <para>When to use: By <see cref="ABroadNameIsDrawnHalfAgainAsLargeBesideTheSmallerNames"/>.</para>
    /// <para>Expected outcome: The styles are equal once their sizes are made equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="plain">The plain style.</param>
    /// <param name="large">The large style.</param>
    private static void AssertSameButSize(PlaceNameStyle plain, PlaceNameStyle large) => Assert.Equal(plain, large with { SizePx = plain.SizePx });

    /// <summary>Water kinds follow zoom and the detail view</summary>
    /// <remarks>
    /// <para>Purpose: Water names follow the same zoom tiers as land names</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Zoom 3 is oceans, zoom 5 oceans and large seas, the detail view large and small water.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WaterKindsFollowZoomAndTheDetailView()
    {
        Assert.Equal([PlaceNameKind.Ocean], PlaceNameRules.VisibleWaterKinds(3, false));
        Assert.Equal([PlaceNameKind.Ocean, PlaceNameKind.MajorWater], PlaceNameRules.VisibleWaterKinds(5, false));
        Assert.Equal([PlaceNameKind.MajorWater, PlaceNameKind.MinorWater], PlaceNameRules.VisibleWaterKinds(3, true));
    }

    /// <summary>Water names use the water type sizes</summary>
    /// <remarks>
    /// <para>Purpose: Water rows stay smaller than the land rows they sit beside, and an ocean stays in capitals</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An ocean is italic, 12 px and in capitals in every view. A large sea is 11 px (Electron 9.75) and a small water 10 px (Electron 8.25), both italic.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WaterNamesUseTheWaterTypeSizes()
    {
        PlaceNameStyle ocean = PlaceNameRules.StyleForView(PlaceNameKind.Ocean, 3, false);
        Assert.True(ocean.Italic);
        Assert.Equal(12, ocean.SizePx);
        Assert.True(ocean.Uppercase);
        Assert.Equal(12, PlaceNameRules.StyleForView(PlaceNameKind.Ocean, 5, false).SizePx);
        Assert.Equal(12, PlaceNameRules.StyleForView(PlaceNameKind.Ocean, 7, true).SizePx);
        Assert.Equal(11, PlaceNameRules.StyleForView(PlaceNameKind.MajorWater, 5, false).SizePx);
        Assert.Equal(10, PlaceNameRules.StyleForView(PlaceNameKind.MinorWater, 7, true).SizePx);
        Assert.True(PlaceNameRules.StyleForView(PlaceNameKind.MajorWater, 5, false).Italic);
        Assert.True(PlaceNameRules.StyleForView(PlaceNameKind.MinorWater, 7, true).Italic);
    }

    /// <summary>A water name is painted at full strength</summary>
    /// <remarks>
    /// <para>Purpose: The ink color does the quieting, so opacity does not</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A small water in the detail view has opacity 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWaterNameIsPaintedAtFullStrength() => Assert.Equal(1.0, PlaceNameRules.KindOpacity(PlaceNameKind.MinorWater, 7, true));

    /// <summary>Land kinds follow zoom and the detail view</summary>
    /// <remarks>
    /// <para>Purpose: Which names may show depends only on the map's zoom and the detail view</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Zoom 3 is continents, zoom 5 continents and countries, the detail view countries and states.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LandKindsFollowZoomAndTheDetailView()
    {
        Assert.Equal([PlaceNameKind.Continent], PlaceNameRules.VisibleLandKinds(3, false));
        Assert.Equal([PlaceNameKind.Continent, PlaceNameKind.Country], PlaceNameRules.VisibleLandKinds(5, false));
        Assert.Equal([PlaceNameKind.Country, PlaceNameKind.State], PlaceNameRules.VisibleLandKinds(3, true));
    }

    /// <summary>Opacity follows the view</summary>
    /// <remarks>
    /// <para>Purpose: A continent beside countries and a country beside states are drawn a little lighter</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 1 alone, and 0.95 beside (Electron 0.8 and 0.6). A state is 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpacityFollowsTheView()
    {
        Assert.Equal(1.0, PlaceNameRules.KindOpacity(PlaceNameKind.Continent, 3, false));
        Assert.Equal(0.95, PlaceNameRules.KindOpacity(PlaceNameKind.Continent, 4, false));
        Assert.Equal(0.95, PlaceNameRules.KindOpacity(PlaceNameKind.Continent, 5, false));
        Assert.Equal(1.0, PlaceNameRules.KindOpacity(PlaceNameKind.Country, 5, false));
        Assert.Equal(0.95, PlaceNameRules.KindOpacity(PlaceNameKind.Country, 3, true));
        Assert.Equal(1.0, PlaceNameRules.KindOpacity(PlaceNameKind.State, 3, true));
    }

    /// <summary>A country waits one zoom level past its minimum</summary>
    /// <remarks>
    /// <para>Purpose: A country shows only once its minimum zoom is a level behind</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Minimum 2 to 4 shows at 5.25, and minimum 5 shows from 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACountryWaitsOneZoomLevelPastItsMinimum()
    {
        PlaceNameFeature Country(double minZoom) => Feature("adm0:X", PlaceNameKind.Country, [Anchor(0, 0, 1)], "X", minZoom);
        PlaceNameKind[] kinds = [PlaceNameKind.Continent, PlaceNameKind.Country];
        foreach (double minZoom in new[] { 2.0, 3.0, 4.0 })
        {
            Assert.True(PlaceNameRules.IsCandidate(Country(minZoom), kinds, 5.25));
        }

        Assert.False(PlaceNameRules.IsCandidate(Country(5), kinds, 5.25));
        Assert.False(PlaceNameRules.IsCandidate(Country(5), kinds, 5.75));
        Assert.True(PlaceNameRules.IsCandidate(Country(5), kinds, 6));
    }

    /// <summary>A state needs its minimum zoom, the linger and room on screen</summary>
    /// <remarks>
    /// <para>Purpose: A state shows when its zoom is near and its largest piece is 40 reference pixels wide</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The five cases of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStateNeedsItsMinimumZoomTheLingerAndRoomOnScreen()
    {
        PlaceNameFeature State(double radius, double minZoom) => Feature("adm1:X", PlaceNameKind.State, [Anchor(0, 0, radius)], "X", minZoom);
        PlaceNameKind[] kinds = [PlaceNameKind.Country, PlaceNameKind.State];
        Assert.True(PlaceNameRules.IsCandidate(State(55_108, 6.7), kinds, 7));
        Assert.False(PlaceNameRules.IsCandidate(State(41_520, 6.7), kinds, 7));
        Assert.True(PlaceNameRules.IsCandidate(State(41_520, 6.7), kinds, 7.5));
        Assert.True(PlaceNameRules.IsCandidate(State(55_108, 8), kinds, 7));
        Assert.False(PlaceNameRules.IsCandidate(State(55_108, 8.6), kinds, 7));
    }

    /// <summary>The largest anchor decides whether a state has room</summary>
    /// <remarks>
    /// <para>Purpose: A small piece must not hide a large one</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A state with a tiny and a large anchor passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLargestAnchorDecidesWhetherAStateHasRoom() =>
        Assert.True(PlaceNameRules.IsCandidate(Feature("adm1:X", PlaceNameKind.State, [Anchor(0, 0, 1_371), Anchor(1, 1, 55_108)], "X", 6.6), [PlaceNameKind.State], 7));

    /// <summary>A continent has no zoom or size test and another kind is refused</summary>
    /// <remarks>
    /// <para>Purpose: Continents show whenever the kinds list them</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Passes at zoom 1.5 for the continent list, and fails for the country and state list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AContinentHasNoZoomOrSizeTestAndAnotherKindIsRefused()
    {
        PlaceNameFeature continent = Feature("continent:X", PlaceNameKind.Continent, [Anchor(0, 0, 0)], "X", 99);
        Assert.True(PlaceNameRules.IsCandidate(continent, [PlaceNameKind.Continent], 1.5));
        Assert.False(PlaceNameRules.IsCandidate(continent, [PlaceNameKind.Country, PlaceNameKind.State], 7));
    }

    /// <summary>Water names follow the radius, the delay and the kind list</summary>
    /// <remarks>
    /// <para>Purpose: A large sea needs room and a delay, and a narrow water only a delay</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The cases of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WaterNamesFollowTheRadiusTheDelayAndTheKindList()
    {
        PlaceNameFeature mediterranean = Water(PlaceNameKind.MajorWater, 330_000, 2, false);
        Assert.False(PlaceNameRules.IsCandidate(mediterranean, [PlaceNameKind.MajorWater], 4.0));
        Assert.True(PlaceNameRules.IsCandidate(mediterranean, [PlaceNameKind.MajorWater], 4.3));
        PlaceNameFeature delayed = Water(PlaceNameKind.MajorWater, 2_000_000, 4, false);
        Assert.False(PlaceNameRules.IsCandidate(delayed, [PlaceNameKind.MajorWater], 4.9));
        Assert.True(PlaceNameRules.IsCandidate(delayed, [PlaceNameKind.MajorWater], 5.0));
        PlaceNameFeature strait = Water(PlaceNameKind.MinorWater, 5_000, 5.7, true);
        Assert.False(PlaceNameRules.IsCandidate(strait, [PlaceNameKind.MinorWater], 7.6));
        Assert.True(PlaceNameRules.IsCandidate(strait, [PlaceNameKind.MinorWater], 7.7));
        Assert.False(PlaceNameRules.IsCandidate(Water(PlaceNameKind.MinorWater, 5_000, 5.7, false), [PlaceNameKind.MinorWater], 8));
        PlaceNameFeature ocean = Water(PlaceNameKind.Ocean, 1_000_000, 9, false);
        Assert.True(PlaceNameRules.IsCandidate(ocean, [PlaceNameKind.Ocean], 1));
        Assert.False(PlaceNameRules.IsCandidate(ocean, [PlaceNameKind.MajorWater, PlaceNameKind.MinorWater], 1));
    }

    /// <summary>Names are written in capitals only for the kinds that use them</summary>
    /// <remarks>
    /// <para>Purpose: Continents, countries and oceans are capitals, the rest as stored</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Country France is FRANCE and a state stays as stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NamesAreWrittenInCapitalsOnlyForTheKindsThatUseThem()
    {
        Assert.Equal("FRANCE", PlaceNameRules.DisplayText(Feature("a", PlaceNameKind.Country, [Anchor(0, 0, 1)], "France")));
        Assert.Equal("Bayern", PlaceNameRules.DisplayText(Feature("b", PlaceNameKind.State, [Anchor(0, 0, 1)], "Bayern")));
    }
}
