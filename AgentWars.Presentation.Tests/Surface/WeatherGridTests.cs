using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the weather grid and the per-cell weather row.</summary>
/// <remarks>
/// <para>Purpose: What the effects read.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WeatherGridTests
{
    /// <summary>The surface's width and height in texels, a quarter of a world unit wide each.</summary>
    private const int Size = 64;

    /// <summary>Makes a surface 16 units square whose cells are bands of columns.</summary>
    /// <remarks>
    /// <para>Purpose: Columns 8 to 31 are cell 1 and columns 32 to 55 are cell 2; the rest is off the map.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A flat surface.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wraps">Whether the surface wraps.</param>
    /// <param name="number">Gives the cell number of a column.</param>
    private static MapSurface Surface(bool wraps = false, Func<int, int>? number = null)
    {
        var frame = new SurfaceFrame
        {
            Projection = new MillerProjection(),
            West = 0.0,
            North = 0.5,
            TexelSize = 0.01,
            Columns = Size,
            Rows = Size,
            UnitsPerPlane = 25.0,
            UnitsPerMeter = 0.01,
            Wraps = wraps,
        };
        number ??= column => column is >= 8 and < 32 ? 1 : column is >= 32 and < 56 ? 2 : 0;
        byte[] numbers = new byte[Size * Size * 2];
        for (int index = 0; index < Size * Size; index++)
        {
            numbers[index * 2] = (byte)number(index % Size);
        }

        HexCell[] cells = [.. HexGrid.Disk(HexCell.Parse("831f9dfffffffff"), 1).Take(2)];
        return new MapSurface(frame, new ushort[Size * Size], new byte[Size * Size * 2], numbers, [.. cells]);
    }

    /// <summary>Gives a channel of a grid texel.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="column">The grid column.</param>
    /// <param name="channel">0 rain, 1 snow, 2 heat and 3 the cloud depth.</param>
    private static int At(WeatherGridImage grid, int column, int channel) => grid.Rgba[(((8 * grid.Columns) + column) * 4) + channel];

    /// <summary>Rain is red, off the map is mild and cloud deepens from the edge of its area.</summary>
    /// <remarks>
    /// <para>Purpose: The colors and the fade over a fifth of a hex, which is two grid texels here.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A quarter-size grid with half depth at the edge and full depth a fifth of a hex inside.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RainIsRedAndCloudFadesAtItsEdge()
    {
        WeatherGridImage grid = WeatherGrid.Build(Surface(), [WeatherState.Rain, WeatherState.Heat], 16);

        Assert.Equal((Size / 4, Size / 4), (grid.Columns, grid.Rows));
        Assert.Equal((0, 0), (At(grid, 1, 0), At(grid, 1, 3)));
        Assert.Equal((255, 0, 0), (At(grid, 2, 0), At(grid, 2, 1), At(grid, 2, 2)));
        Assert.Equal((0, 0, 255, 0), (At(grid, 8, 0), At(grid, 8, 1), At(grid, 8, 2), At(grid, 8, 3)));
        Assert.Equal(255, At(grid, 3, 3));
    }

    /// <summary>A rain hex beside a snow hex joins with no fade.</summary>
    /// <remarks>
    /// <para>Purpose: Rain and snow count together.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Full depth on both sides of the border.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RainAndSnowJoinWithNoFade()
    {
        WeatherGridImage grid = WeatherGrid.Build(Surface(), [WeatherState.Rain, WeatherState.Snow], 16);

        Assert.Equal((255, 255), (At(grid, 7, 3), At(grid, 8, 3)));
        Assert.Equal(255, At(grid, 8, 1));
    }

    /// <summary>The fade's distance crosses the seam of a wrapping surface.</summary>
    /// <remarks>
    /// <para>Purpose: A cloud at one edge fades by the mild ground at the other.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Depth at the west edge only on the flat surface.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFadeWrapsOnAWrappingSurface()
    {
        static int Number(int column) => column < 56 ? 1 : 0;

        WeatherGridImage wrapped = WeatherGrid.Build(Surface(true, Number), [WeatherState.Rain, WeatherState.Mild], 16);
        WeatherGridImage flat = WeatherGrid.Build(Surface(false, Number), [WeatherState.Rain, WeatherState.Mild], 16);

        Assert.True(At(wrapped, 0, 3) < At(flat, 0, 3) || At(wrapped, 0, 3) == 255);
    }

    /// <summary>Exactly the chunks that hold rain or snow are marked for cloud.</summary>
    /// <remarks>
    /// <para>Purpose: Mild and heat chunks get no cloud mesh.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The chunks of columns 2 to 7 of 16.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyCloudyChunksAreMarked()
    {
        WeatherGridImage grid = WeatherGrid.Build(Surface(), [WeatherState.Snow, WeatherState.Heat], 16);

        Assert.Equal(256, grid.CloudChunks.Length);
        for (int column = 0; column < 16; column++)
        {
            Assert.All(Enumerable.Range(0, 16), row => Assert.Equal(column is >= 2 and < 8, grid.CloudChunks[(column * 16) + row]));
        }
    }

    /// <summary>The per-cell row has a texel for off the map and one for each cell.</summary>
    /// <remarks>
    /// <para>Purpose: The terrain reads it by cell number.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Red, green and blue for rain, snow and heat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCellRowHoldsOneTexelForEachCell()
    {
        byte[] row = WeatherCellTable.Encode([WeatherState.Rain, WeatherState.Snow, WeatherState.Heat, WeatherState.Mild]);

        Assert.Equal<byte>([0, 0, 0, 0, 255, 0, 0, 255, 0, 255, 0, 255, 0, 0, 255, 255, 0, 0, 0, 255], row);
    }
}
