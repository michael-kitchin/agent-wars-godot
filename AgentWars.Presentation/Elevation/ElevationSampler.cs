using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Elevation;

/// <summary>Samples heights and water from an elevation pack at any latitude and longitude.</summary>
/// <remarks>
/// <para>Purpose: Turns a position into pixel coordinates on the Web Mercator grid of one zoom, with pixel centers at half coordinates, and reads the pixels around it. The column wraps around the world and the row is clamped, so a point beyond 85.05 degrees takes the nearest row.</para>
/// <para>When to use: When laying a map out on a display frame. One sampler can be used from many threads.</para>
/// <para>Expected outcome: Bilinear samples, or Catmull-Rom heights for smooth ground. A pixel in a tile that the pack does not cover comes from the strategic zoom at the same place, and from sea at 0 m when that is missing too.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ElevationSampler
{
    /// <summary>The pack to read.</summary>
    /// <remarks>
    /// <para>Purpose: Where the tiles come from.</para>
    /// <para>When to use: By <see cref="Pixel"/>.</para>
    /// <para>Expected outcome: An open pack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ElevationPack _pack;

    /// <summary>The zoom that this sampler reads.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the pixel size.</para>
    /// <para>When to use: By every sample.</para>
    /// <para>Expected outcome: The strategic or the battle zoom.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly int _zoom;

    /// <summary>Pixels around the world at this zoom.</summary>
    /// <remarks>
    /// <para>Purpose: The width and height of the whole grid.</para>
    /// <para>When to use: By every sample.</para>
    /// <para>Expected outcome: 256 times 2 to the zoom.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly int _worldPixels;

    /// <summary>Creates a sampler.</summary>
    /// <remarks>
    /// <para>Purpose: Binds a pack to a zoom.</para>
    /// <para>When to use: Once for the strategic map and once for a battle.</para>
    /// <para>Expected outcome: A sampler ready for use.</para>
    /// </remarks>
    /// <param name="pack">The open pack.</param>
    /// <param name="zoom">The zoom to read.</param>
    /// <exception cref="ArgumentOutOfRangeException">The zoom is not from 0 to 20.</exception>
    public ElevationSampler(ElevationPack pack, int zoom)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(zoom);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(zoom, 20);
        _pack = pack;
        _zoom = zoom;
        _worldPixels = ElevationTile.Size << zoom;
    }

    /// <summary>Samples one point.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the 2 by 2 pixels around the point for bilinear, and 4 by 4 for Catmull-Rom heights. The water share is always bilinear.</para>
    /// <para>When to use: For each texel of a surface.</para>
    /// <para>Expected outcome: The height in meters and the water share.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="latitude">The latitude in degrees.</param>
    /// <param name="longitude">The longitude in degrees.</param>
    /// <param name="smooth">Whether to use Catmull-Rom for the height, so that a battle drawn finer than its tiles shows no facets.</param>
    public ElevationSample SampleAt(double latitude, double longitude, bool smooth)
    {
        double clamped = Math.Clamp(latitude, -WebMercator.MaxAbsLatitude, WebMercator.MaxAbsLatitude);
        double x = ((longitude + 180.0) / 360.0 * _worldPixels) - 0.5;
        double mercator = Math.Log(Math.Tan((Math.PI / 4.0) + (clamped * Math.PI / 360.0)));
        double y = ((1.0 - (mercator / Math.PI)) / 2.0 * _worldPixels) - 0.5;
        int column = (int)Math.Floor(x);
        int row = (int)Math.Floor(y);
        double fx = x - column;
        double fy = y - row;
        double water = 0;
        double meters;
        Span<double> h = stackalloc double[16];
        Span<double> w = stackalloc double[16];
        int radius = smooth ? 2 : 1;
        int count = radius * 2;
        for (int j = 0; j < count; j++)
        {
            for (int i = 0; i < count; i++)
            {
                (int height, bool isWater) = Pixel(column - radius + 1 + i, row - radius + 1 + j);
                h[(j * 4) + i] = height;
                w[(j * 4) + i] = isWater ? 1.0 : 0.0;
            }
        }

        if (smooth)
        {
            meters = CubicSurface(h, fx, fy);
            water = BilinearInner(w, fx, fy);
        }
        else
        {
            meters = Bilinear(h, fx, fy, 0);
            water = Bilinear(w, fx, fy, 0);
        }

        return new ElevationSample(meters, water);
    }

    /// <summary>Interpolates the 2 by 2 block in the top left of a 4-wide array.</summary>
    /// <remarks>
    /// <para>Purpose: Plain bilinear interpolation.</para>
    /// <para>When to use: For non-smooth samples.</para>
    /// <para>Expected outcome: The interpolated value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="values">The values, 4 per row.</param>
    /// <param name="fx">The fraction east of the first column.</param>
    /// <param name="fy">The fraction south of the first row.</param>
    /// <param name="offset">The index of the block's first value.</param>
    private static double Bilinear(ReadOnlySpan<double> values, double fx, double fy, int offset)
    {
        double top = values[offset] + ((values[offset + 1] - values[offset]) * fx);
        double bottom = values[offset + 4] + ((values[offset + 5] - values[offset + 4]) * fx);
        return top + ((bottom - top) * fy);
    }

    /// <summary>Interpolates the middle 2 by 2 of a 4 by 4 block.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the bilinear water share from the same 4 by 4 read that the smooth height uses.</para>
    /// <para>When to use: For smooth samples.</para>
    /// <para>Expected outcome: The interpolated value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="values">The 16 values, 4 per row.</param>
    /// <param name="fx">The fraction east of the first middle column.</param>
    /// <param name="fy">The fraction south of the first middle row.</param>
    private static double BilinearInner(ReadOnlySpan<double> values, double fx, double fy) => Bilinear(values, fx, fy, 5);

    /// <summary>Interpolates a 4 by 4 block with Catmull-Rom splines.</summary>
    /// <remarks>
    /// <para>Purpose: A smooth height that reproduces any plane exactly.</para>
    /// <para>When to use: For smooth samples.</para>
    /// <para>Expected outcome: The interpolated height between the middle four values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="values">The 16 values, 4 per row.</param>
    /// <param name="fx">The fraction east of the first middle column.</param>
    /// <param name="fy">The fraction south of the first middle row.</param>
    private static double CubicSurface(ReadOnlySpan<double> values, double fx, double fy)
    {
        Span<double> rows = stackalloc double[4];
        for (int j = 0; j < 4; j++)
        {
            rows[j] = CatmullRom(values[j * 4], values[(j * 4) + 1], values[(j * 4) + 2], values[(j * 4) + 3], fx);
        }

        return CatmullRom(rows[0], rows[1], rows[2], rows[3], fy);
    }

    /// <summary>Interpolates between the middle two of four values.</summary>
    /// <remarks>
    /// <para>Purpose: One-dimensional Catmull-Rom.</para>
    /// <para>When to use: By <see cref="CubicSurface"/>.</para>
    /// <para>Expected outcome: The value at <paramref name="t"/> between <paramref name="p1"/> and <paramref name="p2"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="p0">The value before the segment.</param>
    /// <param name="p1">The value at the segment's start.</param>
    /// <param name="p2">The value at the segment's end.</param>
    /// <param name="p3">The value after the segment.</param>
    /// <param name="t">The position along the segment, from 0 to 1.</param>
    private static double CatmullRom(double p0, double p1, double p2, double p3, double t) =>
        0.5 * ((2 * p1) + ((p2 - p0) * t) + (((2 * p0) - (5 * p1) + (4 * p2) - p3) * t * t) + (((3 * p1) - p0 - (3 * p2) + p3) * t * t * t));

    /// <summary>Reads one pixel, falling back to the strategic zoom and then to sea.</summary>
    /// <remarks>
    /// <para>Purpose: Wraps the column around the world, clamps the row, and finds the pixel's tile.</para>
    /// <para>When to use: By <see cref="SampleAt"/>.</para>
    /// <para>Expected outcome: The height and whether the pixel is water.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="column">The pixel column, which may be outside the world.</param>
    /// <param name="row">The pixel row, which may be outside the world.</param>
    private (int Height, bool IsWater) Pixel(int column, int row)
    {
        int wrapped = ((column % _worldPixels) + _worldPixels) % _worldPixels;
        int clampedRow = Math.Clamp(row, 0, _worldPixels - 1);
        return PixelAt(_zoom, wrapped, clampedRow);
    }

    /// <summary>Reads a pixel of a zoom, or the same place at the strategic zoom when its tile is missing.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a battle at its fine zoom use the coarse tiles at its corners.</para>
    /// <para>When to use: By <see cref="Pixel"/>.</para>
    /// <para>Expected outcome: A stored pixel, or sea at 0 m when no zoom covers it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="atZoom">The zoom to try.</param>
    /// <param name="column">The pixel column at that zoom.</param>
    /// <param name="row">The pixel row at that zoom.</param>
    private (int Height, bool IsWater) PixelAt(int atZoom, int column, int row)
    {
        ElevationTile? tile = _pack.TileAt(new TileAddress(atZoom, column / ElevationTile.Size, row / ElevationTile.Size));
        if (tile is not null)
        {
            return (tile.HeightAt(column % ElevationTile.Size, row % ElevationTile.Size), tile.IsWaterAt(column % ElevationTile.Size, row % ElevationTile.Size));
        }

        int strategic = _pack.Manifest.StrategicZoom;
        if (atZoom <= strategic)
        {
            return (0, true);
        }

        int shift = atZoom - strategic;
        return PixelAt(strategic, column >> shift, row >> shift);
    }
}
