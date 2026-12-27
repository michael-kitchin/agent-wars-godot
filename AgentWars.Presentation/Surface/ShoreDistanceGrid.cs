namespace AgentWars.Presentation.Surface;

/// <summary>Works out how far each stretch of water is from land, on a coarse grid.</summary>
/// <remarks>
/// <para>Purpose: The sea within a quarter of a hex of land is drawn lighter. The shader needs the distance to land at each pixel, so the grid holds it, in world units, capped at the band's width and scaled to 0 to 255. Land is 0. The grid is coarse (a factor of 4 on the surface) because the global map has about 3 million coarse texels, which are built on the loading worker, and the texture is read with linear filtering. A coarse texel is land when any of its texels has a water share below 128. A two-pass chamfer distance with the texel's world size gives the distance, and on a map that wraps the passes run over the columns twice so that distances cross the seam.</para>
/// <para>When to use: Once, on the loading worker, after the surface is built.</para>
/// <para>Expected outcome: Water next to land is about one coarse texel from it, and water far from land is the cap.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ShoreDistanceGrid
{
    /// <summary>The water share below which a texel counts as land.</summary>
    private const int LandBelow = 128;

    /// <summary>Builds the grid.</summary>
    /// <remarks>
    /// <para>Purpose: The one entry point of the class.</para>
    /// <para>When to use: Once for each surface.</para>
    /// <para>Expected outcome: One byte for each coarse texel, row by row, with the grid's size in the outputs.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null surface, <see cref="ArgumentOutOfRangeException"/> for a factor or width that is not positive.</para>
    /// </remarks>
    /// <param name="surface">The surface, which gives the water share and the world's size.</param>
    /// <param name="factor">How many texels of the surface make one coarse texel along each side.</param>
    /// <param name="widthWorld">The distance at which the value is capped, in world units.</param>
    /// <param name="columns">The number of coarse columns.</param>
    /// <param name="rows">The number of coarse rows.</param>
    public static byte[] Build(MapSurface surface, int factor, double widthWorld, out int columns, out int rows)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentOutOfRangeException.ThrowIfLessThan(factor, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(widthWorld, 0.0);
        SurfaceFrame frame = surface.Frame;
        columns = (frame.Columns + factor - 1) / factor;
        rows = (frame.Rows + factor - 1) / factor;
        double stepX = frame.WorldWidth / columns;
        double stepZ = frame.WorldDepth / rows;
        float[] distance = new float[columns * rows];
        ReadOnlySpan<byte> cover = surface.Cover.Span;
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                bool land = false;
                for (int y = row * factor; y < Math.Min(frame.Rows, (row + 1) * factor) && !land; y++)
                {
                    for (int x = column * factor; x < Math.Min(frame.Columns, (column + 1) * factor) && !land; x++)
                    {
                        land = cover[((y * frame.Columns) + x) * 2] < LandBelow;
                    }
                }

                distance[(row * columns) + column] = land ? 0f : float.MaxValue;
            }
        }

        ChamferSweep.Run(distance, new ChamferGrid(columns, rows, frame.Wraps, (float)stepX, (float)stepZ));

        byte[] bytes = new byte[distance.Length];
        for (int index = 0; index < bytes.Length; index++)
        {
            bytes[index] = (byte)Math.Round(Math.Clamp(distance[index] / widthWorld, 0.0, 1.0) * 255.0);
        }

        return bytes;
    }
}
