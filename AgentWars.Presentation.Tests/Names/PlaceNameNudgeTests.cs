using AgentWars.Presentation.Names;

namespace AgentWars.Presentation.Tests.Names;

/// <summary>Tests the move of broad names off narrower ones, ported from <c>mapLabelNudge.test.ts</c>.</summary>
/// <remarks>
/// <para>Purpose: All nine cases of the reference, on an 800 by 600 view.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PlaceNameNudgeTests
{
    /// <summary>The view of the reference's cases.</summary>
    /// <remarks>
    /// <para>Purpose: 800 by 600.</para>
    /// <para>When to use: By each case.</para>
    /// <para>Expected outcome: One view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly PlaceNameView View = new(800, 600);

    /// <summary>The shifts of no earlier frame.</summary>
    /// <remarks>
    /// <para>Purpose: Most cases start with nothing remembered.</para>
    /// <para>When to use: By each case.</para>
    /// <para>Expected outcome: An empty map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<string, PlaceNameShift> NoShifts = [];

    /// <summary>Makes a placed name.</summary>
    /// <remarks>
    /// <para>Purpose: Port of the reference tests' <c>label</c>.</para>
    /// <para>When to use: By each case.</para>
    /// <para>Expected outcome: A name at anchor 0 with no shift.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The id.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    private static PlacedPlaceName Label(string id, PlaceNameKind kind, double x, double y, double width = 100, double height = 36) => new() { FeatureId = id, Kind = kind, Text = id, X = x, Y = y, Width = width, Height = height, AnchorIndex = 0 };

    /// <summary>Makes the small country name that the cases put over a broad name.</summary>
    /// <remarks>
    /// <para>Purpose: Port of the reference tests' <c>small</c>.</para>
    /// <para>When to use: By most cases.</para>
    /// <para>Expected outcome: A 100 by 20 country name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    private static PlacedPlaceName Small(double x, double y) => Label("small", PlaceNameKind.Country, x, y, 100, 20);

    /// <summary>Finds a name of the result.</summary>
    /// <remarks>
    /// <para>Purpose: Port of the reference tests' <c>nudged</c>.</para>
    /// <para>When to use: By each case.</para>
    /// <para>Expected outcome: The name.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when it is missing.</para>
    /// </remarks>
    /// <param name="labels">The result.</param>
    /// <param name="id">The id.</param>
    private static PlacedPlaceName Find(IReadOnlyList<PlacedPlaceName> labels, string id) => labels.Single(label => label.FeatureId == id);

    /// <summary>A clear broad name stays on its anchor</summary>
    /// <remarks>
    /// <para>Purpose: No move when nothing lies on it</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The shift is zero and y is 300.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AClearBroadNameStaysOnItsAnchor()
    {
        PlacedPlaceName moved = Find(PlaceNameNudge.NudgeBroad([Label("broad", PlaceNameKind.Continent, 400, 300), Small(400, 500)], View, NoShifts), "broad");
        Assert.Equal(PlaceNameShift.None, moved.Shift);
        Assert.Equal(300, moved.Y);
    }

    /// <summary>A covered broad name takes the nearest clear spot</summary>
    /// <remarks>
    /// <para>Purpose: The first offset that is clear wins</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Shift (0, -36), y 264, the order unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACoveredBroadNameTakesTheNearestClearSpot()
    {
        IReadOnlyList<PlacedPlaceName> result = PlaceNameNudge.NudgeBroad([Label("broad", PlaceNameKind.Continent, 400, 300), Small(400, 300)], View, NoShifts);
        PlacedPlaceName moved = Find(result, "broad");
        Assert.Equal(new PlaceNameShift(0, -36), moved.Shift);
        Assert.Equal(400, moved.X);
        Assert.Equal(264, moved.Y);
        Assert.Equal(["broad", "small"], result.Select(entry => entry.FeatureId));
    }

    /// <summary>A shifted name stays put while its anchor is blocked</summary>
    /// <remarks>
    /// <para>Purpose: The last shift is kept when it still works</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Shift (12, -48).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShiftedNameStaysPutWhileItsAnchorIsBlocked() =>
        Assert.Equal(new PlaceNameShift(12, -48), Find(PlaceNameNudge.NudgeBroad([Label("broad", PlaceNameKind.Continent, 400, 300), Small(400, 300)], View, new Dictionary<string, PlaceNameShift> { ["broad"] = new(12, -48) }), "broad").Shift);

    /// <summary>A blocked earlier spot is searched again</summary>
    /// <remarks>
    /// <para>Purpose: A remembered zero shift that is now blocked is not kept</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Shift (0, -36).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABlockedEarlierSpotIsSearchedAgain() =>
        Assert.Equal(new PlaceNameShift(0, -36), Find(PlaceNameNudge.NudgeBroad([Label("broad", PlaceNameKind.Continent, 400, 300), Small(400, 300)], View, new Dictionary<string, PlaceNameShift> { ["broad"] = PlaceNameShift.None }), "broad").Shift);

    /// <summary>A shift does not land on another broad name</summary>
    /// <remarks>
    /// <para>Purpose: Moving names avoid each other</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The first broad name goes down 36, the other stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShiftDoesNotLandOnAnotherBroadName()
    {
        IReadOnlyList<PlacedPlaceName> result = PlaceNameNudge.NudgeBroad([Label("broad", PlaceNameKind.Continent, 400, 300), Label("other", PlaceNameKind.Continent, 400, 258), Small(400, 300)], View, NoShifts);
        Assert.Equal(new PlaceNameShift(0, 36), Find(result, "broad").Shift);
        Assert.Equal(PlaceNameShift.None, Find(result, "other").Shift);
    }

    /// <summary>A shift stays inside the view inset</summary>
    /// <remarks>
    /// <para>Purpose: A name near the top cannot move up out of the view</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Shift (0, 36).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShiftStaysInsideTheViewInset() =>
        Assert.Equal(new PlaceNameShift(0, 36), Find(PlaceNameNudge.NudgeBroad([Label("broad", PlaceNameKind.Continent, 400, 30), Small(400, 30)], View, NoShifts), "broad").Shift);

    /// <summary>The fewest overlaps win when nothing is clear</summary>
    /// <remarks>
    /// <para>Purpose: A wall covers every spot, so the least bad one is taken</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Three names come back and the broad one moves (0, -36).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFewestOverlapsWinWhenNothingIsClear()
    {
        IReadOnlyList<PlacedPlaceName> result = PlaceNameNudge.NudgeBroad([Label("broad", PlaceNameKind.Continent, 400, 300), Label("wall", PlaceNameKind.Country, 400, 300, 400, 400), Small(400, 300)], View, NoShifts);
        Assert.Equal(3, result.Count);
        Assert.Equal(new PlaceNameShift(0, -36), Find(result, "broad").Shift);
    }

    /// <summary>A shifted name returns once its anchor is clear</summary>
    /// <remarks>
    /// <para>Purpose: A name does not stay moved for good</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Shift zero and y 300.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShiftedNameReturnsOnceItsAnchorIsClear()
    {
        PlacedPlaceName moved = Find(PlaceNameNudge.NudgeBroad([Label("broad", PlaceNameKind.Continent, 400, 300), Small(400, 500)], View, new Dictionary<string, PlaceNameShift> { ["broad"] = new(12, -48) }), "broad");
        Assert.Equal(PlaceNameShift.None, moved.Shift);
        Assert.Equal(300, moved.Y);
    }

    /// <summary>A single kind does not move</summary>
    /// <remarks>
    /// <para>Purpose: Only a name under a later kind moves</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Both keep a zero shift although a shift was remembered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASingleKindDoesNotMove()
    {
        IReadOnlyList<PlacedPlaceName> result = PlaceNameNudge.NudgeBroad([Label("broad", PlaceNameKind.Continent, 400, 300), Label("other", PlaceNameKind.Continent, 400, 500)], View, new Dictionary<string, PlaceNameShift> { ["broad"] = new(12, 12) });
        Assert.Equal(PlaceNameShift.None, Find(result, "broad").Shift);
        Assert.Equal(PlaceNameShift.None, Find(result, "other").Shift);
        Assert.Equal(300, Find(result, "broad").Y);
    }

    /// <summary>The offsets are nearest first and stay within the maximum</summary>
    /// <remarks>
    /// <para>Purpose: The order of trying is part of the result</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 60 pixels gives 81 spots less the corners, starting at zero then the four nearest by the tie rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOffsetsAreNearestFirstAndStayWithinTheMaximum()
    {
        IReadOnlyList<PlaceNameShift> offsets = PlaceNameNudge.OffsetsWithin(60);
        Assert.Equal(PlaceNameShift.None, offsets[0]);
        Assert.Equal(new PlaceNameShift(0, -12), offsets[1]);
        Assert.Equal(new PlaceNameShift(0, 12), offsets[2]);
        Assert.Equal(new PlaceNameShift(-12, 0), offsets[3]);
        Assert.Equal(new PlaceNameShift(12, 0), offsets[4]);
        Assert.All(offsets, offset => Assert.True(offset.Length <= 60));
        Assert.Equal(offsets.Count, offsets.Distinct().Count());
    }
}
