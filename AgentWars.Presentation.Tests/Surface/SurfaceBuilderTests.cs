using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Elevation;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the layout of a map on its frame.</summary>
/// <remarks>
/// <para>Purpose: Proves that cell numbers equal direct lookups, that border distances behave at edges, at seams and in the interior, that heights match the sampler, and that a real map has every hex on its surface.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class SurfaceBuilderTests
{
    /// <summary>The shared loader of maps.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps map loading to once for the run.</para>
    /// <para>When to use: By the committed-pack test.</para>
    /// <para>Expected outcome: The fixture that xunit supplies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MapFixture _maps;

    /// <summary>Takes the shared fixture.</summary>
    /// <remarks>
    /// <para>Purpose: Lets xunit pass the collection fixture.</para>
    /// <para>When to use: Called by xunit.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The fixture.</param>
    public SurfaceBuilderTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes a Miller frame of the whole world, 512 texels wide.</summary>
    /// <remarks>
    /// <para>Purpose: A small wrapping frame for seam tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A wrapping frame with a texel 2π/512 wide.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static SurfaceFrame SmallWorldFrame()
    {
        var projection = new MillerProjection();
        double texel = 2.0 * Math.PI / 512.0;
        double top = projection.Project(new LatLng(90, 0)).Y;
        return new SurfaceFrame
        {
            Projection = projection,
            West = -Math.PI,
            North = top,
            TexelSize = texel,
            Columns = 512,
            Rows = (int)Math.Ceiling(2.0 * top / texel),
            UnitsPerPlane = 76.0,
            UnitsPerMeter = 0.01,
            Wraps = true,
        };
    }

    /// <summary>Makes a small Miller frame over Europe that does not wrap.</summary>
    /// <remarks>
    /// <para>Purpose: A regional frame whose cells are cut by its edges.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A frame of 160 by 120 texels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static SurfaceFrame SmallRegionFrame()
    {
        var projection = new MillerProjection();
        return new SurfaceFrame
        {
            Projection = projection,
            West = -10.0 * Math.PI / 180.0,
            North = projection.Project(new LatLng(58, 0)).Y,
            TexelSize = 2.0 * Math.PI / (256.0 * 64.0) * 4.0,
            Columns = 160,
            Rows = 120,
            UnitsPerPlane = 50.0,
            UnitsPerMeter = 0.02,
            Wraps = false,
        };
    }

    /// <summary>Makes a request over a plane world pack.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the sampler and the cell list that a request needs.</para>
    /// <para>When to use: By the tests below. The caller disposes the pack and deletes the folder.</para>
    /// <para>Expected outcome: A request whose heights are 3 times the column plus twice the row, minus 1,500.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="cells">The cells.</param>
    /// <param name="resolution">The cells' resolution.</param>
    /// <param name="root">An empty folder to write the pack into.</param>
    /// <param name="pack">Receives the open pack.</param>
    private static SurfaceRequest PlaneRequest(SurfaceFrame frame, ImmutableArray<HexCell> cells, int resolution, string root, out ElevationPack pack)
    {
        TestPackBuilder.WriteWorld(root, "plane", 1, (c, r) => (3 * c) + (2 * r) - 1500, (c, _) => c > 500);
        pack = ElevationPack.Open(root, "plane");
        return new SurfaceRequest { Frame = frame, Sampler = new ElevationSampler(pack, 1), Smooth = false, Cells = cells, Resolution = resolution };
    }

    /// <summary>Runs a check on a request over a plane world pack, then cleans up.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps pack setup and teardown in one place for tests that need a request but not its heights.</para>
    /// <para>When to use: By tests of the cell and border stages.</para>
    /// <para>Expected outcome: The check runs once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="cells">The cells.</param>
    /// <param name="resolution">The cells' resolution.</param>
    /// <param name="check">The assertions.</param>
    private static void WithRequest(SurfaceFrame frame, ImmutableArray<HexCell> cells, int resolution, Action<SurfaceRequest> check)
    {
        string root = TestPackBuilder.NewFolder();
        ElevationPack? pack = null;
        try
        {
            check(PlaneRequest(frame, cells, resolution, root, out pack));
        }
        finally
        {
            pack?.Dispose();
            Directory.Delete(root, true);
        }
    }

    /// <summary>Lists every cell of resolution 1.</summary>
    /// <remarks>
    /// <para>Purpose: The cells of a global map.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: 842 cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImmutableArray<HexCell> AllCells() => [.. HexGrid.ResolutionZeroCells().SelectMany(cell => HexGrid.Children(cell, 1))];

    /// <summary>Every texel's cell number equals a direct lookup, on a wrapping and on a regional frame.</summary>
    /// <remarks>
    /// <para>Purpose: The block search must give the same answer as asking every texel.</para>
    /// <para>When to use: Run after a change to the cell stage.</para>
    /// <para>Expected outcome: No texel differs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CellNumbersEqualDirectLookups()
    {
        ImmutableArray<HexCell> europe = [.. HexGrid.Disk(HexGrid.CellAt(new LatLng(48, 8), 2), 3)];
        foreach ((SurfaceFrame frame, ImmutableArray<HexCell> cells, int resolution) in new[] { (SmallWorldFrame(), AllCells(), 1), (SmallRegionFrame(), europe, 2) })
        {
            WithRequest(frame, cells, resolution, request =>
            {
                ushort[] numbers = CellNumberGrid.Fill(request, CancellationToken.None);
                int wrong = 0;
                for (int row = 0; row < frame.Rows; row++)
                {
                    for (int column = 0; column < frame.Columns; column++)
                    {
                        HexCell direct = HexGrid.CellAt(frame.LatLngAt(column + 0.5, row + 0.5), resolution);
                        wrong += numbers[(row * frame.Columns) + column] == cells.IndexOf(direct) + 1 ? 0 : 1;
                    }
                }

                Assert.Equal(0, wrong);
            });
        }
    }

    /// <summary>Border distances are small on an edge, grow inward, and agree across the seam.</summary>
    /// <remarks>
    /// <para>Purpose: An edge texel is within one texel of its cell's outline, a texel 5 or more texels from every other cell reads far, and the first and last columns of a wrapping frame match.</para>
    /// <para>When to use: Run after a change to the border stage.</para>
    /// <para>Expected outcome: The three properties hold on the whole frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BorderDistancesBehave()
    {
        SurfaceFrame frame = SmallWorldFrame();
        WithRequest(frame, AllCells(), 1, request =>
        {
            ushort[] numbers = CellNumberGrid.Fill(request, CancellationToken.None);
            byte[] border = BorderDistanceGrid.Compute(request, numbers, CancellationToken.None);
            int columns = frame.Columns;
            int seamChecked = 0;
            for (int row = 0; row < frame.Rows - 1; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    int index = (row * columns) + column;
                    int east = (row * columns) + ((column + 1) % columns);
                    int south = ((row + 1) * columns) + column;
                    if (numbers[index] != numbers[east] || numbers[index] != numbers[south])
                    {
                        Assert.True(border[index] <= BorderDistanceGrid.Encode(1.5), $"edge texel {column},{row} has {border[index]}");
                    }

                    if (column == columns - 1)
                    {
                        seamChecked++;
                        byte first = border[row * columns];
                        byte last = border[index];
                        if (numbers[index] == numbers[row * columns])
                        {
                            Assert.InRange(Math.Abs(first - last), 0, 40);
                        }
                        else
                        {
                            Assert.True(first <= 40 && last <= 40, $"seam row {row} has {first} and {last}");
                        }
                    }
                }
            }

            Assert.True(seamChecked > 300);
            int deepChecked = 0;
            for (int row = 6; row < frame.Rows - 6; row += 3)
            {
                for (int column = 0; column < columns; column += 3)
                {
                    bool deep = true;
                    for (int dy = -5; dy <= 5 && deep; dy += 5)
                    {
                        for (int dx = -5; dx <= 5 && deep; dx += 5)
                        {
                            deep = numbers[(((row + dy) * columns) + ((column + dx + columns) % columns))] == numbers[(row * columns) + column];
                        }
                    }

                    if (deep)
                    {
                        deepChecked++;
                        Assert.True(border[(row * columns) + column] >= BorderDistanceGrid.Encode(3.0), $"deep texel {column},{row}");
                    }
                }
            }

            Assert.True(deepChecked > 1000);
        });
    }

    /// <summary>Heights and water match the sampler, negative heights included.</summary>
    /// <remarks>
    /// <para>Purpose: The stored height is the sampled meters, rounded, plus 12,000.</para>
    /// <para>When to use: Run after a change to the height stage.</para>
    /// <para>Expected outcome: Equal values, and at least one negative height was tested.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HeightsMatchTheSampler()
    {
        string root = TestPackBuilder.NewFolder();
        ElevationPack? pack = null;
        try
        {
            SurfaceFrame frame = SmallWorldFrame();
            SurfaceRequest request = PlaneRequest(frame, AllCells(), 1, root, out pack);
            MapSurface surface = SurfaceBuilder.Build(request, CancellationToken.None);
            int negatives = 0;
            for (int row = 4; row < frame.Rows - 4; row += 7)
            {
                for (int column = 0; column < frame.Columns; column += 11)
                {
                    LatLng point = frame.LatLngAt(column + 0.5, row + 0.5);
                    ElevationSample sample = request.Sampler.SampleAt(point.Latitude, point.Longitude, smooth: false);
                    Assert.Equal((int)Math.Round(sample.Meters), surface.MetersAt(column, row));
                    Assert.Equal((byte)Math.Round(sample.WaterShare * 255.0), surface.WaterAt(column, row));
                    negatives += surface.MetersAt(column, row) < 0 ? 1 : 0;
                }
            }

            Assert.True(negatives > 10);
            Assert.Equal(frame.Columns * frame.Rows, surface.Heights.Length);
            Assert.Equal(AllCells()[surface.CellNumberAt(100, 100) - 1], surface.CellAt(100, 100));
        }
        finally
        {
            pack?.Dispose();
            Directory.Delete(root, true);
        }
    }

    /// <summary>A cancelled build stops.</summary>
    /// <remarks>
    /// <para>Purpose: The builder checks for cancellation in each row.</para>
    /// <para>When to use: Run after a change to the builder.</para>
    /// <para>Expected outcome: An <see cref="OperationCanceledException"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CancelledBuildStops()
    {
        string root = TestPackBuilder.NewFolder();
        ElevationPack? pack = null;
        try
        {
            SurfaceRequest request = PlaneRequest(SmallWorldFrame(), AllCells(), 1, root, out pack);
            using var cancelled = new CancellationTokenSource();
            cancelled.Cancel();
            Assert.ThrowsAny<OperationCanceledException>(() => SurfaceBuilder.Build(request, cancelled.Token));
        }
        finally
        {
            pack?.Dispose();
            Directory.Delete(root, true);
        }
    }

    /// <summary>Western Europe builds from the committed pack in Miller, and every hex has texels.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the real map, the real elevation pack and the frame.</para>
    /// <para>When to use: Run after a change to the builder or the pack.</para>
    /// <para>Expected outcome: <c>Cells</c> equals the map's hexes and every cell number appears.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WesternEuropeBuildsFromTheCommittedPack()
    {
        GameMap map = _maps.Map("western_europe");
        using ElevationPack pack = ElevationPack.Open(AgentWars.Core.Tests.Support.PackFolder.Root(), "western_europe");
        SurfaceFrame frame = SurfaceFrames.ForMap(map, new MillerProjection(), pack.Manifest.StrategicZoom);
        MapSurface surface = SurfaceBuilder.Build(
            new SurfaceRequest { Frame = frame, Sampler = new ElevationSampler(pack, pack.Manifest.StrategicZoom), Smooth = false, Cells = [.. map.Hexes.Keys], Resolution = map.Profile.Resolutions.Strategic },
            CancellationToken.None);
        Assert.Equal(map.Hexes.Keys.ToArray(), surface.Cells.ToArray());
        HashSet<int> seen = [];
        for (int row = 0; row < frame.Rows; row++)
        {
            for (int column = 0; column < frame.Columns; column++)
            {
                seen.Add(surface.CellNumberAt(column, row));
            }
        }

        Assert.Equal(surface.Cells.Length, seen.Count(number => number > 0));
        Assert.Contains(0, seen);
    }
}
