using AgentWars.Presentation.Names;
using static AgentWars.Presentation.Tests.Names.PlaceNameTestData;

namespace AgentWars.Presentation.Tests.Names;

/// <summary>Tests the choice of anchors and the overlap pass, ported from <c>mapLabelPlacement.test.ts</c>.</summary>
/// <remarks>
/// <para>Purpose: The rule cases of that file (kinds, opacity, candidates) are in <see cref="PlaceNameRulesTests"/>. These are the cases of the placement itself, on a 200 by 200 view where a point projects to its own coordinates.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PlaceNamePlacementTests
{
    /// <summary>Builds an input on the reference's 200 by 200 view.</summary>
    /// <remarks>
    /// <para>Purpose: Port of the reference tests' <c>input</c>: latitude is y, longitude is x, and each text is 20 by 10.</para>
    /// <para>When to use: By each case.</para>
    /// <para>Expected outcome: The input.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="features">The features.</param>
    /// <param name="kinds">The kinds shown.</param>
    /// <param name="previous">The anchors of the last frame, or null.</param>
    /// <param name="zoom">The zoom.</param>
    private static PlaceNameInput Input(PlaceNameFeature[] features, PlaceNameKind[] kinds, Dictionary<string, int>? previous = null, double zoom = 4) => new()
    {
        Features = features,
        Kinds = kinds,
        Zoom = zoom,
        View = new PlaceNameView(200, 200),
        Project = (latitude, longitude) => (longitude, latitude),
        Measure = _ => (20, 10),
        PreviousAnchors = previous ?? [],
    };

    /// <summary>An off-screen primary anchor yields to a fragment on screen</summary>
    /// <remarks>
    /// <para>Purpose: The main anchor may be outside the view</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The fragment, index 1, is chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOffScreenPrimaryAnchorYieldsToAFragmentOnScreen()
    {
        IReadOnlyList<PlacedPlaceName> placed = PlaceNamePlacement.Place(Input([Feature("adm0:AAA", PlaceNameKind.Country, [Anchor(0, 0, 0), Anchor(100, 100, 1_000_000_000)])], [PlaceNameKind.Country]));
        Assert.Single(placed);
        Assert.Equal(1, placed[0].AnchorIndex);
    }

    /// <summary>The previous anchor is kept while it stays usable</summary>
    /// <remarks>
    /// <para>Purpose: Names must not jump between frames</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Anchor 1 stays chosen although the main anchor is usable.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePreviousAnchorIsKeptWhileItStaysUsable()
    {
        IReadOnlyList<PlacedPlaceName> placed = PlaceNamePlacement.Place(Input(
            [Feature("adm0:AAA", PlaceNameKind.Country, [Anchor(100, 100, 0), Anchor(40, 40, 1_000_000_000)])],
            [PlaceNameKind.Country],
            new Dictionary<string, int> { ["adm0:AAA"] = 1 }));
        Assert.Equal(1, placed[0].AnchorIndex);
    }

    /// <summary>A state that overlaps a country is painted over it</summary>
    /// <remarks>
    /// <para>Purpose: Kinds are placed in order, so a state follows a country</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The country first, then the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStateThatOverlapsACountryIsPaintedOverIt()
    {
        IReadOnlyList<PlacedPlaceName> placed = PlaceNamePlacement.Place(Input(
            [
                Feature("adm1:BBB", PlaceNameKind.State, [Anchor(100, 100, 1_000_000_000)], "State"),
                Feature("adm0:AAA", PlaceNameKind.Country, [Anchor(100, 100, 0)], "Country"),
            ],
            [PlaceNameKind.Country, PlaceNameKind.State]));
        Assert.Equal(["adm0:AAA", "adm1:BBB"], placed.Select(label => label.FeatureId));
    }

    /// <summary>Two overlapping states keep one</summary>
    /// <remarks>
    /// <para>Purpose: Two names of one kind may not meet</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The one with the smaller id stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoOverlappingStatesKeepOne()
    {
        IReadOnlyList<PlacedPlaceName> placed = PlaceNamePlacement.Place(Input(
            [
                Feature("adm1:BBB", PlaceNameKind.State, [Anchor(100, 100, 1_000_000_000)], "Second"),
                Feature("adm1:AAA", PlaceNameKind.State, [Anchor(100, 100, 1_000_000_000)], "First"),
            ],
            [PlaceNameKind.State]));
        Assert.Equal(["adm1:AAA"], placed.Select(label => label.FeatureId));
    }

    /// <summary>A continent that overlaps a country is kept</summary>
    /// <remarks>
    /// <para>Purpose: Names of different kinds may overlap here, and the nudge moves them</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Both stay, the continent first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AContinentThatOverlapsACountryIsKept()
    {
        IReadOnlyList<PlacedPlaceName> placed = PlaceNamePlacement.Place(Input(
            [
                Feature("continent:EUROPE", PlaceNameKind.Continent, [Anchor(100, 100, 0)], "Europe"),
                Feature("adm0:FRA", PlaceNameKind.Country, [Anchor(100, 100, 0)], "France"),
            ],
            [PlaceNameKind.Continent, PlaceNameKind.Country]));
        Assert.Equal(["continent:EUROPE", "adm0:FRA"], placed.Select(label => label.FeatureId));
    }

    /// <summary>A fragment thinner than the text is rejected</summary>
    /// <remarks>
    /// <para>Purpose: A thin piece cannot hold the name</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Nothing is placed, the main anchor being off screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFragmentThinnerThanTheTextIsRejected() =>
        Assert.Empty(PlaceNamePlacement.Place(Input([Feature("adm0:AAA", PlaceNameKind.Country, [Anchor(0, 0, 0), Anchor(100, 100, 1)])], [PlaceNameKind.Country])));

    /// <summary>The state with more room wins a collision between equal ranks</summary>
    /// <remarks>
    /// <para>Purpose: Equal features are ordered by the larger radius first</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The state with the larger radius stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStateWithMoreRoomWinsACollisionBetweenEqualRanks()
    {
        IReadOnlyList<PlacedPlaceName> placed = PlaceNamePlacement.Place(Input(
            [
                Feature("adm1:AAA", PlaceNameKind.State, [Anchor(100, 100, 1_000_000_000)]),
                Feature("adm1:BBB", PlaceNameKind.State, [Anchor(100, 100, 2_000_000_000)]),
            ],
            [PlaceNameKind.State]));
        Assert.Equal(["adm1:BBB"], placed.Select(label => label.FeatureId));
    }

    /// <summary>Two overlapping water names both keep an anchor</summary>
    /// <remarks>
    /// <para>Purpose: The overlap of water is settled later, with shifts</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Both are chosen, in id order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoOverlappingWaterNamesBothKeepAnAnchor()
    {
        IReadOnlyList<PlacedPlaceName> chosen = PlaceNamePlacement.ChooseAnchors(Input(
            [
                Feature("sea-a", PlaceNameKind.MajorWater, [Anchor(100, 100, 2_000_000)], "A", 0),
                Feature("sea-b", PlaceNameKind.MajorWater, [Anchor(100, 100, 2_000_000)], "B", 0),
            ],
            [PlaceNameKind.MajorWater],
            null,
            5));
        Assert.Equal(["sea-a", "sea-b"], chosen.Select(label => label.FeatureId));
    }

    /// <summary>A point that cannot be projected has no anchor</summary>
    /// <remarks>
    /// <para>Purpose: A point behind the camera or outside a region's frame must not be used</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The feature is left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APointThatCannotBeProjectedHasNoAnchor()
    {
        PlaceNameInput input = Input([Feature("adm0:AAA", PlaceNameKind.Country, [Anchor(100, 100, 0)])], [PlaceNameKind.Country]) with { Project = (_, _) => null };
        Assert.Empty(PlaceNamePlacement.Place(input));
    }

    /// <summary>At most 150 land names are kept</summary>
    /// <remarks>
    /// <para>Purpose: The cap of a frame</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A row of 200 names that do not meet leaves 150.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AtMostOneHundredFiftyLandNamesAreKept()
    {
        PlaceNameFeature[] row = [.. Enumerable.Range(0, 200).Select(index => Feature($"adm0:{index:D3}", PlaceNameKind.Country, [Anchor(100, 24 + (index * 10), 0)]))];
        PlaceNameInput input = Input(row, [PlaceNameKind.Country]) with { Measure = _ => (0.1, 0.1), View = new PlaceNameView(2200, 200) };
        Assert.Equal(PlaceNameRules.MaxLandNames, PlaceNamePlacement.Place(input).Count);
    }
}
