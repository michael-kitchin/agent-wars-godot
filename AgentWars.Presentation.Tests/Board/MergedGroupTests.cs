using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests the groups of street squares that merged blocks and heaps are cut and fitted from.</summary>
/// <remarks>
/// <para>Purpose: On whole real maps, no merged block or heap leaves its hex, stands on water or covers a mark, and no small town is lost.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class MergedGroupTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Where counts are printed.</summary>
    private readonly ITestOutputHelper _output;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <param name="maps">The shared maps.</param>
    /// <param name="output">Where counts are printed.</param>
    public MergedGroupTests(MapFixture maps, ITestOutputHelper output)
    {
        _maps = maps;
        _output = output;
    }

    /// <summary>Squares on both sides of the middle are grouped by rounding down, and a rectangle is the largest free one that is no bar and holds a counted square.</summary>
    [Fact]
    public void GroupsRoundDownAndRectanglesFit()
    {
        Assert.Equal([-2, -1, -1, 0, 0, 1], new[] { -3, -2, -1, 0, 1, 2 }.Select(value => MergedGroupCutter.FloorDivide(value, 2)));

        // An L: a column of three squares and a row of three that share a corner.
        HashSet<(int Column, int Row)> shape = [(0, 0), (0, 1), (0, 2), (1, 2), (2, 2)];
        SquareSpan span = SquareSpan.Of(shape);
        Assert.Equal(new SquareSpan(0, 2, 0, 2), span);
        Assert.Equal((0, 0, 1, 2), MergedGroupCutter.LargestRectangle(span, shape.Contains, shape));
        Assert.Equal((1, 2, 2, 1), MergedGroupCutter.LargestRectangle(span, shape.Contains, new HashSet<(int, int)> { (2, 2) }));
        Assert.Equal((0, 0, 3, 3), MergedGroupCutter.LargestRectangle(span, _ => true, shape));
        Assert.Equal((0, 0, 0, 0), MergedGroupCutter.LargestRectangle(span, _ => false, shape));
    }

    /// <summary>A short span is widened to half its group on both sides, and never past the group.</summary>
    [Fact]
    public void AShortSpanIsWidenedInsideItsGroup()
    {
        Assert.Equal(new SquareSpan(2, 5, 0, 3), new SquareSpan(3, 4, 0, 0).Widened(8));
        Assert.Equal(new SquareSpan(-4, -1, -8, -2), new SquareSpan(-1, -1, -8, -2).Widened(8));
        Assert.Equal(new SquareSpan(0, 0, 1, 1), new SquareSpan(0, 0, 1, 1).Widened(2));
        Assert.Equal(new SquareSpan(0, 2, 3, 5), new SquareSpan(0, 2, 5, 5).Widened(6));
    }

    /// <summary>Two preparations give equal groups, no square is in two groups and every hex with a block has a block to show.</summary>
    /// <param name="mapId">The map.</param>
    [Theory]
    [MemberData(nameof(MergedSamples.Maps), MemberType = typeof(MergedSamples))]
    public void GroupsAreStableAndEveryTownKeepsOne(string mapId)
    {
        var city = new MergedSamples(_maps, mapId);
        UrbanSpots again = UrbanSpots.Prepare(city.Map, city.Surface);
        foreach (int step in CityMergeScale.Steps.Skip(1))
        {
            foreach (HexCell hex in city.Hexes)
            {
                ImmutableArray<MergedGroup> groups = MergedGroupCutter.Cut(city.Surface, city.Spots, hex, step);
                ImmutableArray<MergedGroup> other = MergedGroupCutter.Cut(city.Surface, again, hex, step);

                Assert.Equal(groups.Select(Facts), other.Select(Facts));
                Assert.Equal(groups.SelectMany(group => group.Squares), other.SelectMany(group => group.Squares));
                GroupSquare[] squares = [.. groups.SelectMany(group => group.Squares)];
                Assert.Equal(squares.Length, squares.Select(square => (square.Column, square.Row)).Distinct().Count());
                Assert.All(groups, group => Assert.All(group.Squares, square => Assert.Equal(
                    (group.Column, group.Row),
                    (MergedGroupCutter.FloorDivide(square.Column, step), MergedGroupCutter.FloorDivide(square.Row, step)))));
                if (!city.Spots.Standing(hex, 0).IsEmpty)
                {
                    Assert.Contains(groups, group => group.Built);
                }
            }
        }

        static object Facts(MergedGroup group) => (group.Column, group.Row, group.Built, group.Needed, group.Footprint, group.Heap);
    }

    /// <summary>Every merged block lies in its hex, on dry land, clear of the piece, of every other block and of each cell with a mark of its own, and is no bar.</summary>
    /// <param name="mapId">The map.</param>
    [Theory]
    [MemberData(nameof(MergedSamples.Maps), MemberType = typeof(MergedSamples))]
    public void BlocksStayWhereSingleBlocksMayStand(string mapId)
    {
        var city = new MergedSamples(_maps, mapId);
        foreach (HexCell hex in city.Hexes.Where(hex => !city.Spots.Standing(hex, 0).IsEmpty))
        {
            StreetLattice grid = city.Grid(hex);
            WorldPoint coin = city.Surface.Frame.WorldAt(HexGrid.Center(hex));
            int resolution = city.Map.Profile.Resolutions.Tactical;
            foreach (int step in CityMergeScale.Steps.Skip(1))
            {
                List<(double U, double V, double Across, double Down)> placed = [];
                foreach (MergedGroup group in MergedGroupCutter.Cut(city.Surface, city.Spots, hex, step).Where(group => group.Built))
                {
                    BlockFootprint block = group.Footprint;
                    (double u, double v) = grid.GridOf(block.Center);
                    double across = HintKinds.BlockWidth * block.Width * block.StretchX / grid.Spacing;
                    double down = HintKinds.BlockWidth * block.Width * block.StretchZ / grid.Spacing;
                    placed.Add((u, v, across, down));
                    Assert.True(Math.Max(across, down) <= (2.0 * Math.Min(across, down)) + 1e-9, $"{hex} step {step} has a bar of {across} by {down}");

                    int alongU = 2 * (int)Math.Ceiling(across);
                    int alongV = 2 * (int)Math.Ceiling(down);
                    IEnumerable<(double, double)> outline = Enumerable.Range(0, alongU + 1).SelectMany(part => new[] { ((2.0 * part / alongU) - 1.0, -1.0), ((2.0 * part / alongU) - 1.0, 1.0) })
                        .Concat(Enumerable.Range(1, alongV - 1).SelectMany(part => new[] { (-1.0, (2.0 * part / alongV) - 1.0), (1.0, (2.0 * part / alongV) - 1.0) }));
                    foreach ((double du, double dv) in outline)
                    {
                        WorldPoint point = grid.PointAt(u + (du * across / 2.0), v + (dv * down / 2.0));
                        Assert.False(HintPlacement.IsWaterAt(city.Surface, point), $"{hex} step {step} stands on water");
                        HexCell under = HexGrid.CellAt(city.Surface.Frame.LatLngAtWorld(point.X, point.Z), resolution);
                        Assert.True(HexGrid.Parent(under, hex.Resolution) == hex, $"{hex} step {step} leaves its hex");
                        Assert.True(Math.Sqrt(Math.Pow(point.X - coin.X, 2) + Math.Pow(point.Z - coin.Z, 2)) >= HintPlacement.FreeRadius - (0.71 * grid.Spacing), $"{hex} step {step} reaches under the piece");
                    }

                    for (int column = (int)Math.Floor(u - (across / 2.0)); column <= (int)Math.Floor(u + (across / 2.0)); column++)
                    {
                        for (int row = (int)Math.Floor(v - (down / 2.0)); row <= (int)Math.Floor(v + (down / 2.0)); row++)
                        {
                            if (Math.Abs(column + 0.5 - u) < across / 2.0 && Math.Abs(row + 0.5 - v) < down / 2.0)
                            {
                                WorldPoint middle = grid.PointAt(column + 0.5, row + 0.5);
                                HexCell cell = HexGrid.CellAt(city.Surface.Frame.LatLngAtWorld(middle.X, middle.Z), resolution);
                                Assert.Equal(hex, HexGrid.Parent(cell, hex.Resolution));
                                Assert.True(HintPlacement.IsDry(city.Surface, middle, grid.Yaw, grid.Spacing, HintKind.Block), $"{hex} step {step} covers a wet square");
                                Assert.False(city.Map.CityNames.ContainsKey(cell), $"{hex} step {step} covers the city name of {cell}");
                                Assert.False(city.Map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) && (tactical.IsAirport || tactical.IsSeaport), $"{hex} step {step} covers the port in {cell}");
                                Assert.True(Math.Sqrt(Math.Pow(middle.X - coin.X, 2) + Math.Pow(middle.Z - coin.Z, 2)) >= HintPlacement.FreeRadius, $"{hex} step {step} covers a square under the piece");
                            }
                        }
                    }
                }

                for (int first = 0; first < placed.Count; first++)
                {
                    for (int second = first + 1; second < placed.Count; second++)
                    {
                        Assert.True(Math.Abs(placed[first].U - placed[second].U) >= ((placed[first].Across + placed[second].Across) / 2.0) - 1e-9
                            || Math.Abs(placed[first].V - placed[second].V) >= ((placed[first].Down + placed[second].Down) / 2.0) - 1e-9, $"{hex} step {step} has blocks that overlap");
                    }
                }
            }
        }
    }

    /// <summary>Merged heaps lie on land, in their hex and off water but for the few that are at their least width, and stay low.</summary>
    /// <param name="mapId">The map.</param>
    [Theory]
    [MemberData(nameof(MergedSamples.Maps), MemberType = typeof(MergedSamples))]
    public void HeapsStayInTheirHexAndLow(string mapId)
    {
        var city = new MergedSamples(_maps, mapId);
        int resolution = city.Map.Profile.Resolutions.Tactical;
        (int heaps, int past, int close) = (0, 0, 0);
        foreach (int step in CityMergeScale.Steps.Skip(1))
        {
            foreach (HexCell hex in city.Hexes)
            {
                foreach (HintSpot heap in MergedGroupCutter.Cut(city.Surface, city.Spots, hex, step).Select(group => group.Heap))
                {
                    heaps++;
                    double scale = HintKinds.BlockWidth * heap.Width;
                    Assert.False(HintPlacement.IsWaterAt(city.Surface, heap.Point), $"{hex} step {step} heap in water");
                    Assert.True(heap.Scale * heap.Height < 0.75, $"{hex} step {step} heap {heap.Scale * heap.Height} high");
                    Assert.True(heap.Scale * heap.Height <= 1.6 * scale, $"{hex} step {step} heap is a spike");
                    ImmutableArray<double> reaches = HintFootprint.Reaches(HintKind.Rubble);
                    WorldPoint[] outline =
                    [
                        .. Enumerable.Range(0, reaches.Length).Select(part =>
                        {
                            double angle = part * Math.Tau / reaches.Length;
                            double x = Math.Cos(angle) * reaches[part] * scale;
                            double z = Math.Sin(angle) * reaches[part] * scale;
                            return new WorldPoint(heap.Point.X + (x * Math.Cos(heap.Yaw)) + (z * Math.Sin(heap.Yaw)), heap.Point.Z - (x * Math.Sin(heap.Yaw)) + (z * Math.Cos(heap.Yaw)));
                        }),
                    ];
                    bool inside = outline.All(point => HexGrid.Parent(HexGrid.CellAt(city.Surface.Frame.LatLngAtWorld(point.X, point.Z), resolution), hex.Resolution) == hex);
                    past += inside && outline.All(point => !HintPlacement.IsWaterAt(city.Surface, point)) ? 0 : 1;
                    close += inside && HintPlacement.IsDry(city.Surface, heap.Point, heap.Yaw, scale, HintKind.Rubble) ? 0 : 1;
                }
            }
        }

        _output.WriteLine($"{mapId}: of {heaps} merged heaps, {past} reach past their hex or over water at their least width, and {close} past their hex or within a texel of water");
        Assert.True(past < 0.02 * heaps, $"{past} of {heaps}");
    }

    /// <summary>A hex that can only show heaps keeps one once it has lost a city that shows a heap in the close view.</summary>
    /// <param name="mapId">The map.</param>
    [Theory]
    [MemberData(nameof(MergedSamples.Maps), MemberType = typeof(MergedSamples))]
    public void AHexOfHeapsAloneStillShowsOne(string mapId)
    {
        var city = new MergedSamples(_maps, mapId);
        HexCell[] alone = [.. city.Hexes.Where(hex => city.Spots.Standing(hex, 0).IsEmpty && !city.Spots.Fallen(hex, int.MaxValue).IsEmpty)];
        _output.WriteLine($"{mapId}: {alone.Length} hexes with heaps only");
        Assert.NotEmpty(alone);
        foreach (HexCell hex in alone)
        {
            int cities = city.Map.Hexes[hex].Infrastructure.UrbanCells;
            foreach (int step in CityMergeScale.Steps.Skip(1))
            {
                ImmutableArray<MergedGroup> groups = MergedGroupCutter.Cut(city.Surface, city.Spots, hex, step);
                for (int lost = 1; lost <= cities; lost++)
                {
                    if (!city.Spots.Fallen(hex, lost).IsEmpty)
                    {
                        Assert.Contains(groups, group => group.Squares.Count(square => square.Place < lost) >= group.Needed);
                    }
                }
            }
        }
    }
}
