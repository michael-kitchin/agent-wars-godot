using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Lines;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Lines;

/// <summary>Tests the cutting of lines to the area near a battle.</summary>
/// <remarks>
/// <para>Purpose: Proves that only runs near the center stay, and that no far chord is drawn across a battle's frame.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LinesNearTests
{
    /// <summary>The center of the tests.</summary>
    private static readonly LatLng Center = new(48.0, 11.0);

    /// <summary>Makes a line from points on the ground.</summary>
    /// <remarks>
    /// <para>Purpose: Short form for the tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A road.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="places">Latitude and longitude pairs.</param>
    private static GroundLine Road(params (double Latitude, double Longitude)[] places) =>
        new(GroundLineKind.Road, [.. places.Select(place => new LatLng(place.Latitude, place.Longitude))]);

    /// <summary>A line far away disappears.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the type.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFarLineDisappears()
    {
        Assert.Empty(LinesNear.Within([Road((-30, 100), (-31, 101))], Center, 100));
    }

    /// <summary>A long line becomes one short run, with the segments that come near.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the type.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALongLineBecomesOneShortRun()
    {
        GroundLine line = Road((40, 0), (45, 5), (48.1, 11.1), (48.2, 11.2), (52, 18), (55, 30));

        ImmutableArray<GroundLine> runs = LinesNear.Within([line], Center, 30);

        GroundLine run = Assert.Single(runs);
        Assert.Equal([line.Points[1], line.Points[2], line.Points[3], line.Points[4]], run.Points);
        Assert.Equal(GroundLineKind.Road, run.Kind);
    }

    /// <summary>A line that passes the area twice becomes two runs.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the type.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALineThatPassesTwiceBecomesTwoRuns()
    {
        GroundLine line = Road((48.1, 11.1), (48.2, 11.2), (10, 100), (-20, 120), (48.0, 10.9), (47.9, 11.0));

        ImmutableArray<GroundLine> runs = LinesNear.Within([line], Center, 30);

        Assert.Equal(2, runs.Length);
        Assert.Equal(3, runs[0].Points.Length);
        Assert.Equal(3, runs[1].Points.Length);
    }

    /// <summary>A long segment with both ends far away stays when it crosses the area.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the type.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALongSegmentThatCrossesTheAreaStays()
    {
        Assert.Single(LinesNear.Within([Road((30, 11), (70, 11))], Center, 30));
    }

    /// <summary>A long segment that passes beside the area is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the type.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALongSegmentThatPassesBesideTheAreaIsDropped()
    {
        Assert.Empty(LinesNear.Within([Road((30, -40), (30, 60))], Center, 30));
    }

    /// <summary>A line across the antimeridian works.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the type.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALineAcrossTheAntimeridianWorks()
    {
        var center = new LatLng(0, 179.9);
        GroundLine line = Road((0, 179.5), (0.05, -179.5), (0.1, -170));

        ImmutableArray<GroundLine> runs = LinesNear.Within([line], center, 200);

        Assert.Equal(3, Assert.Single(runs).Points.Length);
        Assert.Empty(LinesNear.Within([line], new LatLng(0, 0), 200));
    }

    /// <summary>A line from the far side, put through the cut and the tiles, leaves no piece across the battle frame.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the cut fixes what the azimuthal frame breaks: two points on opposite far sides of the Earth project to opposite sides of the plane, and their chord passes the battle.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChordFromTheFarSideNeverCrossesTheFrame()
    {
        HexCell hex = HexCell.Parse("831f9dfffffffff");
        ImmutableArray<HexCell> cells = BattleArea.CellsFor(hex, new HashSet<HexCell> { hex }, 6);
        LatLng center = HexGrid.Center(hex);
        SurfaceFrame frame = SurfaceFrames.ForBattle(cells, center, 6);
        var projection = new AzimuthalProjection(center);
        GroundLine around = new(GroundLineKind.Road, [projection.Unproject(new PlanePoint(2.9, 0)), projection.Unproject(new PlanePoint(-2.9, 0))]);

        int without = LineTiles.Build(frame, [around]).All.Sum(tile => tile.Pieces.Length);
        ImmutableArray<GroundLine> cut = LinesNear.Within([around], center, 600);
        int with = LineTiles.Build(frame, cut).All.Sum(tile => tile.Pieces.Length);

        Assert.True(without > 0, "Without the cut, the far chord is drawn across the frame.");
        Assert.Empty(cut);
        Assert.Equal(0, with);
    }
}
