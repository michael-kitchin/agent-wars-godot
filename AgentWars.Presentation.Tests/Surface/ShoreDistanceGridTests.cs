using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the grid of distances from the sea to the shore.</summary>
/// <remarks>
/// <para>Purpose: The shallow band reads this grid, so its values must follow the chamfer rule, hold the cap and cross the seam of a wrapping map.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ShoreDistanceGridTests
{
    /// <summary>The width of the made-up world and of its texels' world size, 1 unit for each texel.</summary>
    private const int Size = 64;

    /// <summary>Makes a surface whose texels are one world unit across, with land where a rule says.</summary>
    /// <remarks>
    /// <para>Purpose: Exact distances need a known texel size.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A surface with water share 255 where the rule is false and 0 where it is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wraps">Whether the world wraps.</param>
    /// <param name="land">Tells whether a texel is land.</param>
    private static MapSurface Surface(bool wraps, Func<int, int, bool> land)
    {
        var frame = new SurfaceFrame
        {
            Projection = new MillerProjection(),
            West = 0.0,
            North = 0.5,
            TexelSize = 0.01,
            Columns = Size,
            Rows = Size,
            UnitsPerPlane = 100.0,
            UnitsPerMeter = 0.01,
            Wraps = wraps,
        };
        byte[] cover = new byte[Size * Size * 2];
        for (int row = 0; row < Size; row++)
        {
            for (int column = 0; column < Size; column++)
            {
                cover[((row * Size) + column) * 2] = land(column, row) ? (byte)0 : (byte)255;
            }
        }

        return new MapSurface(frame, new ushort[Size * Size], cover, new byte[Size * Size * 2], []);
    }

    /// <summary>Water next to land is one step away, and water k steps away is k steps within one step.</summary>
    /// <remarks>
    /// <para>Purpose: The chamfer distance is right along a row.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: With a factor of 1 and a width of 64 units, the value k is about k times 255 / 64.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DistanceGrowsOneStepAtATime()
    {
        MapSurface surface = Surface(false, (column, _) => column == 0);

        byte[] grid = ShoreDistanceGrid.Build(surface, 1, 64.0, out int columns, out int rows);

        Assert.Equal((Size, Size), (columns, rows));
        for (int k = 1; k < 30; k++)
        {
            double expected = k * 255.0 / 64.0;
            Assert.InRange(grid[(10 * columns) + k], expected - (255.0 / 64.0), expected + (255.0 / 64.0));
        }
    }

    /// <summary>Land is 0 and the cap holds.</summary>
    /// <remarks>
    /// <para>Purpose: The shader mixes nothing on land, and far water has the full value.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: 0 on land and 255 beyond the width.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LandIsZeroAndTheCapHolds()
    {
        MapSurface surface = Surface(false, (column, _) => column == 0);

        byte[] grid = ShoreDistanceGrid.Build(surface, 1, 5.0, out int columns, out _);

        Assert.Equal(0, grid[5 * columns]);
        Assert.Equal(255, grid[(5 * columns) + 40]);
        Assert.Equal(255, grid[(5 * columns) + 6]);
    }

    /// <summary>A coarse texel is land when any of its texels is land.</summary>
    /// <remarks>
    /// <para>Purpose: The grid keeps thin land that a coarser grid would lose.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A coarse texel that holds one land texel is 0, and the grid is a quarter of the size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACoarseTexelWithAnyLandIsLand()
    {
        MapSurface surface = Surface(false, (column, row) => column == 9 && row == 9);

        byte[] grid = ShoreDistanceGrid.Build(surface, 4, 20.0, out int columns, out int rows);

        Assert.Equal((Size / 4, Size / 4), (columns, rows));
        Assert.Equal(0, grid[(2 * columns) + 2]);
        Assert.True(grid[(2 * columns) + 3] > 0);
    }

    /// <summary>The distance crosses the seam of a wrapping map and stops at the edge of a map that does not wrap.</summary>
    /// <remarks>
    /// <para>Purpose: The Pacific's coast at 180 degrees must have its band on both sides.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The last column is one step from land in column 0 when the map wraps, and far from it when it does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DistanceCrossesTheSeamOnlyWhenTheMapWraps()
    {
        byte[] wrapped = ShoreDistanceGrid.Build(Surface(true, (column, _) => column == 0), 1, 64.0, out int columns, out _);
        byte[] flat = ShoreDistanceGrid.Build(Surface(false, (column, _) => column == 0), 1, 64.0, out _, out _);

        Assert.InRange(wrapped[(10 * columns) + Size - 1], 1, 8);
        Assert.True(flat[(10 * columns) + Size - 1] > 200);
    }
}
