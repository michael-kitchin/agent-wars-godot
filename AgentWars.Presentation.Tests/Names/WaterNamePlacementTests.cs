using AgentWars.Presentation.Names;

namespace AgentWars.Presentation.Tests.Names;

/// <summary>Tests the settling of water names, ported from <c>mapWaterLabelPlacement.test.ts</c>.</summary>
/// <remarks>
/// <para>Purpose: All five cases of the reference, on a 1000 by 800 view.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WaterNamePlacementTests
{
    /// <summary>The view of the reference's cases.</summary>
    /// <remarks>
    /// <para>Purpose: 1000 by 800.</para>
    /// <para>When to use: By each case.</para>
    /// <para>Expected outcome: One view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly PlaceNameView View = new(1000, 800);

    /// <summary>Makes a placed name.</summary>
    /// <remarks>
    /// <para>Purpose: Port of the reference tests' <c>label</c>.</para>
    /// <para>When to use: By each case.</para>
    /// <para>Expected outcome: A name at anchor 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The id.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    private static PlacedPlaceName Label(string id, PlaceNameKind kind, double x, double y, double width = 40, double height = 16) => new() { FeatureId = id, Kind = kind, Text = id, X = x, Y = y, Width = width, Height = height, AnchorIndex = 0 };

    /// <summary>A clear water name stays on its anchor</summary>
    /// <remarks>
    /// <para>Purpose: Nothing blocks it</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One name, zero shift, at 500 by 400.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AClearWaterNameStaysOnItsAnchor()
    {
        IReadOnlyList<PlacedPlaceName> placed = WaterNamePlacement.Settle([Label("sea", PlaceNameKind.MajorWater, 500, 400)], View, [], new Dictionary<string, PlaceNameShift>());
        Assert.Single(placed);
        Assert.Equal(PlaceNameShift.None, placed[0].Shift);
        Assert.Equal(500, placed[0].X);
        Assert.Equal(400, placed[0].Y);
    }

    /// <summary>A blocked water name moves off the land name</summary>
    /// <remarks>
    /// <para>Purpose: A water name gives way to a land name</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: It moves up and no longer meets the land name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABlockedWaterNameMovesOffTheLandName()
    {
        PlaceNameBox land = Label("land", PlaceNameKind.Country, 500, 400).Box;
        IReadOnlyList<PlacedPlaceName> placed = WaterNamePlacement.Settle([Label("sea", PlaceNameKind.MajorWater, 500, 400)], View, [land], new Dictionary<string, PlaceNameShift>());
        Assert.Single(placed);
        Assert.True(placed[0].Y < 400);
        Assert.False(placed[0].Box.Meets(land, PlaceNameRules.CollisionPaddingPx));
    }

    /// <summary>A water name boxed in within 36 px is omitted</summary>
    /// <remarks>
    /// <para>Purpose: Water never covers land names</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Nothing is settled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWaterNameBoxedInWithin36PxIsOmitted() =>
        Assert.Empty(WaterNamePlacement.Settle([Label("sea", PlaceNameKind.MajorWater, 500, 400)], View, [Label("land", PlaceNameKind.Country, 500, 400, 200, 200).Box], new Dictionary<string, PlaceNameShift>()));

    /// <summary>Two water names on one anchor do not cover each other</summary>
    /// <remarks>
    /// <para>Purpose: The second one moves or goes</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The first stays, and any second one is clear of it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoWaterNamesOnOneAnchorDoNotCoverEachOther()
    {
        IReadOnlyList<PlacedPlaceName> placed = WaterNamePlacement.Settle([Label("first", PlaceNameKind.MajorWater, 500, 400), Label("second", PlaceNameKind.MajorWater, 500, 400)], View, [], new Dictionary<string, PlaceNameShift>());
        Assert.Equal(2, placed.Count);
        Assert.Equal("first", placed[0].FeatureId);
        Assert.Equal(PlaceNameShift.None, placed[0].Shift);
        Assert.NotEqual(PlaceNameShift.None, placed[1].Shift);
        Assert.False(placed[0].Box.Meets(placed[1].Box, PlaceNameRules.CollisionPaddingPx));
    }

    /// <summary>A clear previous water shift is kept</summary>
    /// <remarks>
    /// <para>Purpose: A name that moved stays moved while that is clear</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Shift (0, -36).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AClearPreviousWaterShiftIsKept()
    {
        IReadOnlyList<PlacedPlaceName> placed = WaterNamePlacement.Settle(
            [Label("sea", PlaceNameKind.MajorWater, 500, 400)],
            View,
            [Label("land", PlaceNameKind.Country, 500, 400).Box],
            new Dictionary<string, PlaceNameShift> { ["sea"] = new(0, -36) });
        Assert.Single(placed);
        Assert.Equal(new PlaceNameShift(0, -36), placed[0].Shift);
    }

    /// <summary>At most 40 water names are kept</summary>
    /// <remarks>
    /// <para>Purpose: The cap of a frame</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A row of 60 names that do not meet leaves 40.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AtMostFortyWaterNamesAreKept()
    {
        PlacedPlaceName[] row = [.. Enumerable.Range(0, 60).Select(index => Label($"sea{index:D2}", PlaceNameKind.MajorWater, 30 + (index * 15), 400, 10, 10))];
        Assert.Equal(WaterNamePlacement.MaxNames, WaterNamePlacement.Settle(row, View, [], new Dictionary<string, PlaceNameShift>()).Count);
    }
}
