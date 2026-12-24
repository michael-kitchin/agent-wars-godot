using System.Collections.Immutable;
using AgentWars.Presentation.Lines;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Lines;

/// <summary>Tests which tiles of the detail lines are built and dropped.</summary>
/// <remarks>
/// <para>Purpose: The scheduler asks for the tiles near the camera, nearest first, keeps at most 60, never drops a tile that the camera sees, and asks for nothing beyond distance 36.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LineTileSchedulerTests
{
    /// <summary>The detail level that shows every kind.</summary>
    /// <remarks>
    /// <para>Purpose: The scheduler only needs to know which kinds show.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A level with the detail view on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly MapDetailLevel Detail = new(6.0, true);

    /// <summary>Makes a frame 64 units wide and 48 deep.</summary>
    /// <remarks>
    /// <para>Purpose: A map that wraps, with 10 columns of tiles and 8 rows, small enough to build in a test.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static SurfaceFrame Frame() => new()
    {
        Projection = new MillerProjection(),
        West = -Math.PI,
        North = 1.0,
        TexelSize = 2.0 * Math.PI / 64.0,
        Columns = 64,
        Rows = 48,
        UnitsPerPlane = 64.0 / (2.0 * Math.PI),
        UnitsPerMeter = 0.5,
        Wraps = true,
    };

    /// <summary>Makes tiles with a road in every part of the map.</summary>
    /// <remarks>
    /// <para>Purpose: Every tile of the grid then holds a piece, so each view has tiles to ask for.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Tiles of a grid of roads three units apart.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    private static LineTiles Grid(SurfaceFrame frame)
    {
        List<GroundLine> lines = [];
        for (double at = -31.0; at < 32.0; at += 3.0)
        {
            lines.Add(new GroundLine(GroundLineKind.Road, [frame.LatLngAtWorld(at, -23.5), frame.LatLngAtWorld(at, 23.5)]));
        }

        for (double at = -23.0; at < 24.0; at += 3.0)
        {
            lines.Add(new GroundLine(GroundLineKind.Road, [frame.LatLngAtWorld(-31.5, at), frame.LatLngAtWorld(31.5, at)]));
        }

        return LineTiles.Build(frame, lines);
    }

    /// <summary>Makes the ground that a camera at a place sees.</summary>
    /// <remarks>
    /// <para>Purpose: A box of 10 by 8 units around the place.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A rectangle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="x">The place along x.</param>
    /// <param name="z">The place along z.</param>
    private static GroundRect Around(double x, double z) => new(x - 5.0, z - 4.0, x + 5.0, z + 4.0);

    /// <summary>The tiles come nearest first, and none is asked for twice.</summary>
    /// <remarks>
    /// <para>Purpose: The worker should start with what the camera looks at, and a second look at the same view must add nothing.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The distances to the middle of the view never fall, and the second step builds nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TilesComeNearestFirstAndNoneIsAskedForTwice()
    {
        SurfaceFrame frame = Frame();
        var scheduler = new LineTileScheduler(Grid(frame), frame);

        LineTileStep first = scheduler.Plan(Detail, Around(0.0, 0.0), 22.0, 0.0, 0.0);
        LineTileStep second = scheduler.Plan(Detail, Around(0.0, 0.0), 22.0, 0.0, 0.0);

        Assert.True(first.Build.Length > 4);
        double[] distances = [.. first.Build.Select(tile => Math.Sqrt(Math.Pow(((tile.Bounds.MinX + tile.Bounds.MaxX) / 2.0) - 0.0, 2) + Math.Pow(((tile.Bounds.MinZ + tile.Bounds.MaxZ) / 2.0) - 0.0, 2)))];
        Assert.Equal(distances.Order(), distances);
        Assert.Empty(second.Build);
        Assert.True(second.Missing);
    }

    /// <summary>A built tile is not missing, and the flag falls when all the shown tiles are built.</summary>
    /// <remarks>
    /// <para>Purpose: The map stays in its loading state while a tile that the view shows is missing.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Missing until every requested tile is reported built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MissingFallsWhenEveryShownTileIsBuilt()
    {
        SurfaceFrame frame = Frame();
        var scheduler = new LineTileScheduler(Grid(frame), frame);
        LineTileStep step = scheduler.Plan(Detail, Around(0.0, 0.0), 22.0, 0.0, 0.0);

        foreach (LineTile tile in step.Build)
        {
            scheduler.Built(tile);
        }

        Assert.False(scheduler.Plan(Detail, Around(0.0, 0.0), 22.0, 0.0, 0.0).Missing);
    }

    /// <summary>It holds at most 60 tiles once the camera has moved on, and never drops one that the camera sees.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds the memory while the camera pans over the whole map.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: After a sweep over the map the scheduler holds 60 or fewer tiles, and no dropped tile was among the tiles near the camera at that step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ItHoldsSixtyAndNeverDropsATileThatIsSeen()
    {
        SurfaceFrame frame = Frame();
        LineTiles tiles = Grid(frame);
        var scheduler = new LineTileScheduler(tiles, frame);
        int dropped = 0;
        for (double x = -30.0; x <= 30.0; x += 2.0)
        {
            for (double z = -20.0; z <= 20.0; z += 8.0)
            {
                GroundRect view = Around(x, z);
                LineTileStep step = scheduler.Plan(Detail, view, 22.0, x, z);
                HashSet<(GroundLineKind, int, int)> seen = [.. tiles.Near(view).Select(item => (item.Tile.Kind, item.Tile.Column, item.Tile.Row))];
                Assert.All(step.Drop, tile => Assert.DoesNotContain((tile.Kind, tile.Column, tile.Row), seen));
                dropped += step.Drop.Length;
                foreach (LineTile tile in step.Build)
                {
                    scheduler.Built(tile);
                }
            }
        }

        Assert.True(dropped > 0);
        Assert.InRange(scheduler.Held, 1, LineTileScheduler.Limit);
    }

    /// <summary>It asks for nothing beyond distance 36, and at every distance where the detail view can be on.</summary>
    /// <remarks>
    /// <para>Purpose: The detail view can be on up to distance 34.3, so tiles must be requested there, and beyond 36 the lines are not worth loading.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Tiles are asked for at 20, 22.2, 25.3, 30 and 36, and none at 36.01 or 140, whatever the level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(20.0, true)]
    [InlineData(22.2, true)]
    [InlineData(25.3, true)]
    [InlineData(34.3, true)]
    [InlineData(36.0, true)]
    [InlineData(36.01, false)]
    [InlineData(140.0, false)]
    public void ItAsksOnlyWithinTheRequestDistance(double distance, bool asks)
    {
        SurfaceFrame frame = Frame();
        var scheduler = new LineTileScheduler(Grid(frame), frame);

        LineTileStep step = scheduler.Plan(new MapDetailLevel(6.0, false), Around(0.0, 0.0), distance, 0.0, 0.0);

        Assert.Equal(asks, step.Build.Length > 0);
        Assert.Empty(step.Drop);
    }

    /// <summary>A scheduler with no limit asks for the tiles in the footprint at any distance.</summary>
    /// <remarks>
    /// <para>Purpose: A battle always draws its roads and railways, and its camera works in the battle's own units, hundreds of units away at its widest view.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Tiles are asked for at 36.01, 140 and 342, and the default scheduler still asks for none there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(36.01)]
    [InlineData(140.0)]
    [InlineData(342.5)]
    public void WithNoLimitItAsksAtEveryDistance(double distance)
    {
        SurfaceFrame frame = Frame();
        var unlimited = new LineTileScheduler(Grid(frame), frame, double.PositiveInfinity);
        var limited = new LineTileScheduler(Grid(frame), frame);
        var level = new MapDetailLevel(6.0, true);

        Assert.NotEmpty(unlimited.Plan(level, Around(0.0, 0.0), distance, 0.0, 0.0).Build);
        Assert.Empty(limited.Plan(level, Around(0.0, 0.0), distance, 0.0, 0.0).Build);
    }
}
